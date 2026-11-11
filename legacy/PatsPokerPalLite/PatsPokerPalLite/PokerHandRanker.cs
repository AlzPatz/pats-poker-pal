using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace PatsPokerPal
{
    public class PokerHandRanker
    {
            //THE POKER HAND RANKER CREATES RANK TABLES FOR ALL POSSIBLE POKER HANDS. IS ABLE TO ANALYSIS A 7 CARD HAND
            //AND RETURN THE HIGHEST RANKING 5 CARD HAND THAT CAN BE CREATED FROM THE 7 CARDS GIVEN
            //=========================================================================================================

            //Much Respect goes out to Cactus Kev's with his invention of Unique Prime Number Multiples as Hand Identifiers!!!!!!!!
            //(As you can guess it is with primes and their multiples that i distinquish between unique hands without
            //Needing to worry about card order!!)

            //HOW THE METHOD CALCULATEHANDRANK() ACCEPTS 7 CARDS AND RETURNS RANK AND 5 CARDS IN ARRAYS
            //int[,] HandOfSevenCards = new int[7, 2]; //So two dimensional array, basically holding Card Value and Suit
            //int[,] HandOfFiveCards = new int[5, 2]; //SO this will eventually hold the best 5 cards out of seven

            //List Prime Numbers (First 13) put in our packet of 2 to 14
            public int[] primes = new int[15]; //The additional 2 are so i can just use primes[2] for the prime number related to 2.
        
            public int SizeOfAll; //Max Array Sizes (Non Flush)
            public int SizeofFlushes; //Max Flush Array Size

            public int[] NonSuitedHandRanks;
            public int[] FlushHandRanks;

            //=========================================================================================================
            //THE HAND RANKINGS FOR THE POKER HANDS WILL BE PRECALCULATED WHEN THE OBJECT IS CREATED
            //Constructor for PokerHandRanker
            public PokerHandRanker()
            {
                //Define Prime Numbers
                primes[0] = 0;
                primes[1] = 0;
                primes[2] = 2;
                primes[3] = 3;
                primes[4] = 5;
                primes[5] = 7;
                primes[6] = 11;
                primes[7] = 13;
                primes[8] = 17;
                primes[9] = 19;
                primes[10] = 23;
                primes[11] = 29;
                primes[12] = 31;
                primes[13] = 37;
                primes[14] = 41;

                //Set array sizes            
                SizeOfAll = 41 * 41 * 41 * 41 * 37;
                SizeofFlushes = 41 * 37 * 31 * 29 * 23;

                //So what are the ranks, well there are 2,598,960 different hands in poker, but only 7,462 distint ones!
                //Therefore our ranking is one to 7,462!
                //We will say that The lower the number the better (remember this when comparing numbers!)
                //So....
                /*
                 * STRAIGHT FLUSH = 1 to 10
                 * FOUR OF A KIND = 11 to 166
                 * FULL HOUSES = 167 to 322
                 * FLUSH = 323 to 1599
                 * STRAIGHT = 1600 to 1609
                 * THREE OF A KING = 1610 to 2467
                 * TWO PAIR = 2468 to 3325
                 * ONE PAIR = 3326 to 6185
                 * HIGH CARD = 6186 to 7462
                */

                //This function compares the prime number multiplication of the cards with the array and get the rank!
                //Set up the Large Hand Rank Arrays (ALl possible card combinations and resulting Card Rank)
                NonSuitedHandRanks = new int[SizeOfAll + 1]; //The plus one is so i dont shift down one whenever referenciong array
                FlushHandRanks = new int[SizeofFlushes + 1]; //The plus one is so i dont shift down one whenever referenciong array

                //Create Hand Rank Array
                //Console.WriteLine("Initializing Rank Arrays...");
                //NOw do that s**t thing where i have to declare each f*****g integer

                //Declare all the Hand Rank Integers
                for (int i = 0; i < (SizeOfAll + 1); i++)
                {
                    NonSuitedHandRanks[i] = new int();
                    NonSuitedHandRanks[i] = 0;
                }

                //Declare all the Flush Rank Integers
                for (int i = 0; i < (SizeofFlushes + 1); i++)
                {
                    FlushHandRanks[i] = new int();
                    FlushHandRanks[i] = 0;
                }

                //Generate our ranks
                //Console.WriteLine("Populating Non-Suited Rank Array...");
                CalculateHandRanksByCardValues(ref NonSuitedHandRanks, ref primes);
                //Console.WriteLine("Populating Flush Rank Array...");
                CalculateHandRanksByFlush(ref FlushHandRanks, ref primes);
                //Console.WriteLine("Creating Hand Identification Object...");
                //Create hand naming object
                //HandNamer handNamer = new HandNamer(); //Hand Name wil be created in program, not in this class
                //Console.WriteLine("Done!");
            }




            //CALCULATE HAND RANK - SENDS ALL COMBINATIONS OF 5 CARDS OUT OF 7 TO THE HANK RANKER
            //==========================================================================================================================================================
            //This Method basically sends every possible 5 card combination of 7 to the hand ranker and then returns the top rank
            public int CalculateHandRank(ref int[] NonSuitedHandRanks, ref int[] FlushHandRanks,
                                    ref int[] primes, ref int[,] HandOfSevenCards, ref int[,] HandOfFiveCards, bool ReturnHand, 
                                                                                                    ref int FlushSuit, ref bool boolReturnFlush)
            {
                int[,] TopHand = new int[5, 2];

                int TopRank = 10000; //so default 0 is not lower than any hand!
                int temporaryRank = 10000;
                int number = 0;

                int count = 0; //Used to skip holes
                bool pass = false;

                //COunt Variables
                int h1;
                int h2;
                int k;

                //For sending back flush
                bool tempFlushBack = false;
               

                //This follows the 'moving hole' method to get all the combinations of the five cards out.
                //loved this when i worked out how to do it!

                for (h1 = 0; h1 < 6; h1++)
                {

                    for (h2 = h1 + 1; h2 < 7; h2++)
                    {
                        count = 0;

                        //Now do the assignment
                        for (k = 0; k < 5; k++)
                        {
                            pass = false;

                            do
                            {
                                if (((k + count) == h1) || ((k + count) == h2))
                                {
                                    count = count + 1;
                                }
                                else
                                {
                                    pass = true;
                                }
                            } while (pass == false);

                            //Assign Number
                            HandOfFiveCards[k, 0] = HandOfSevenCards[k + count, 0];
                            HandOfFiveCards[k, 1] = HandOfSevenCards[k + count, 1];



                        }

                        //Now we have hand of 5, we do the check
                        number = primes[HandOfFiveCards[0, 0]] *
                                    primes[HandOfFiveCards[1, 0]] *
                                    primes[HandOfFiveCards[2, 0]] *
                                    primes[HandOfFiveCards[3, 0]] *
                                    primes[HandOfFiveCards[4, 0]];

                        //Check for Flush
                        if ((HandOfFiveCards[0, 1] == HandOfFiveCards[1, 1]) &&
                            (HandOfFiveCards[1, 1] == HandOfFiveCards[2, 1]) &&
                            (HandOfFiveCards[2, 1] == HandOfFiveCards[3, 1]) &&
                            (HandOfFiveCards[3, 1] == HandOfFiveCards[4, 1]))
                        {
                            //We have flush
                            temporaryRank = FlushHandRanks[number];
                            //Set up temp variables
                            tempFlushBack = true;                            
                        }
                        else
                        {
                            //Not Flush
                            temporaryRank = NonSuitedHandRanks[number];
                            tempFlushBack = false;  
                        }
                        //Replace if higher
                        if (temporaryRank < TopRank)
                        {
                            if (ReturnHand)
                            {
                                TopHand[0, 0] = HandOfFiveCards[0, 0];
                                TopHand[1, 0] = HandOfFiveCards[1, 0];
                                TopHand[2, 0] = HandOfFiveCards[2, 0];
                                TopHand[3, 0] = HandOfFiveCards[3, 0];
                                TopHand[4, 0] = HandOfFiveCards[4, 0];

                                TopHand[0, 1] = HandOfFiveCards[0, 1];
                                TopHand[1, 1] = HandOfFiveCards[1, 1];
                                TopHand[2, 1] = HandOfFiveCards[2, 1];
                                TopHand[3, 1] = HandOfFiveCards[3, 1];
                                TopHand[4, 1] = HandOfFiveCards[4, 1];
                            }

                            //So set up the variables if its a flush or not (changes the referenced fluish variables sent to this function)
                            if (tempFlushBack)
                            {
                                //if is flush (these are the referenced values)
                                boolReturnFlush = true;
                                FlushSuit = HandOfFiveCards[0, 1];
                            }

                            else
                            {
                                //if is flush (these are the referenced values)
                                boolReturnFlush = false;
                                //FlushSuit = HandOfFiveCards[0, 1]; //No need to return suit if not a flsuh
                            }

                            TopRank = temporaryRank;
                        }



                    }
                }
                /*
                //Replace if higher [I REMOVED THIS AS IT SEEMED POINTLESS????]
                if (temporaryRank < TopRank)
                {
                    if (ReturnHand)
                    {
                        TopHand[0, 0] = HandOfFiveCards[0, 0];
                        TopHand[1, 0] = HandOfFiveCards[1, 0];
                        TopHand[2, 0] = HandOfFiveCards[2, 0];
                        TopHand[3, 0] = HandOfFiveCards[3, 0];
                        TopHand[4, 0] = HandOfFiveCards[4, 0];

                        TopHand[0, 1] = HandOfFiveCards[0, 1];
                        TopHand[1, 1] = HandOfFiveCards[1, 1];
                        TopHand[2, 1] = HandOfFiveCards[2, 1];
                        TopHand[3, 1] = HandOfFiveCards[3, 1];
                        TopHand[4, 1] = HandOfFiveCards[4, 1];
                    }

                    TopRank = temporaryRank;
                }

                 */

                if (ReturnHand)
                {
                    HandOfFiveCards[0, 0] = TopHand[0, 0];
                    HandOfFiveCards[1, 0] = TopHand[1, 0];
                    HandOfFiveCards[2, 0] = TopHand[2, 0];
                    HandOfFiveCards[3, 0] = TopHand[3, 0];
                    HandOfFiveCards[4, 0] = TopHand[4, 0];

                    HandOfFiveCards[0, 1] = TopHand[0, 1];
                    HandOfFiveCards[1, 1] = TopHand[1, 1];
                    HandOfFiveCards[2, 1] = TopHand[2, 1];
                    HandOfFiveCards[3, 1] = TopHand[3, 1];
                    HandOfFiveCards[4, 1] = TopHand[4, 1];
                }
                return TopRank;
            }

        //==========================================================================================================================================================
            
        //QUICK AND DIRETY RANK CALCULATOR!!! TAKES LESS INPUTS

            //This Method basically sends every possible 5 card combination of 7 to the hand ranker and then returns the top rank
            public int CalculateHandRank(ref int[] NonSuitedHandRanks, ref int[] FlushHandRanks,
                                    ref int[] primes, ref int[,] HandOfSevenCards, ref int[,] HandOfFiveCards)
            {
                int[,] TopHand = new int[5, 2];

                int TopRank = 10000; //so default 0 is not lower than any hand!
                int temporaryRank = 10000;
                int number = 0;

                int count = 0; //Used to skip holes
                bool pass = false;

                //COunt Variables
                int h1;
                int h2;
                int k;


                //This follows the 'moving hole' method to get all the combinations of the five cards out.
                //loved this when i worked out how to do it!

                for (h1 = 0; h1 < 6; h1++)
                {

                    for (h2 = h1 + 1; h2 < 7; h2++)
                    {
                        count = 0;

                        //Now do the assignment
                        for (k = 0; k < 5; k++)
                        {
                            pass = false;

                            do
                            {
                                if (((k + count) == h1) || ((k + count) == h2))
                                {
                                    count = count + 1;
                                }
                                else
                                {
                                    pass = true;
                                }
                            } while (pass == false);

                            //Assign Number
                            HandOfFiveCards[k, 0] = HandOfSevenCards[k + count, 0];
                            HandOfFiveCards[k, 1] = HandOfSevenCards[k + count, 1];



                        }

                        //Now we have hand of 5, we do the check
                        number = primes[HandOfFiveCards[0, 0]] *
                                    primes[HandOfFiveCards[1, 0]] *
                                    primes[HandOfFiveCards[2, 0]] *
                                    primes[HandOfFiveCards[3, 0]] *
                                    primes[HandOfFiveCards[4, 0]];

                        //Check for Flush
                        if ((HandOfFiveCards[0, 1] == HandOfFiveCards[1, 1]) &&
                            (HandOfFiveCards[1, 1] == HandOfFiveCards[2, 1]) &&
                            (HandOfFiveCards[2, 1] == HandOfFiveCards[3, 1]) &&
                            (HandOfFiveCards[3, 1] == HandOfFiveCards[4, 1]))
                        {
                            //We have flush
                            temporaryRank = FlushHandRanks[number];
                        
                        }
                        else
                        {
                            //Not Flush
                            temporaryRank = NonSuitedHandRanks[number];
                           
                        }
                        //Replace if higher
                        if (temporaryRank < TopRank)
                        {
    
                            TopRank = temporaryRank;
                        }



                    }
                }
                return TopRank;
            }

            //==========================================================================================================================================================



        //CALCULATE HAND RANKS BY CARD VALUES (IE NOT FLUSH) - POPULATES OUT NON FLUSH RANK TABLE 
        //==========================================================================================================================================================
        //THIS IS WHERE THE MAGIC HAPPENS
            private static void CalculateHandRanksByCardValues(ref int[] ranks, ref int[] primes)
            {
                int arrayPos = 0;
                int temporaryRank = 0;
                int counti = 0;
                int countj = 0;
                int snumber = 0;
                int truecount = 0;

                //S**t so this is it, rank all the hands!
                //THis only ranks them based on cards, so when i write the code that returns 
                //the rank of a hand, if then i must always check for flush, straight flush and 
                //royal flush first!
                /* 
                 * STRAIGHT FLUSH = 1 to 10 (Checked for from other table)
                 * FOUR OF A KIND = 11 to 166
                 * FULL HOUSE = 167 to 322
                 * FLUSH = 323 to 1599 (Checked for from another table)
                 * STRAIGHT = 1600 to 1609
                 * THREE OF A KIND = 1610 to 2467
                 * TWO PAIR = 2468 to 3325
                 * ONE PAIR = 3326 to 6185
                 * HIGH CARD = 6186 to 7462
                */


                //Remeber once each hand is generated we must check it is
                //not already a higher hand, just check array !=0 (As rank array is set to 0 at the start!

                //FOUR OF A KIND
                //Ranked between 11 and 166
                //SO we have each four of a kind and then each seperate kicker

                counti = 0;

                //Count Variables
                int i;
                int j;

                for (i = 2; i < 15; i++)
                {
                    counti = counti + 1;
                    countj = 0; //so we know real rank of j (as skips one)

                    for (j = 2; j < 15; j++)
                    {

                        //Check 5th card is not 4th card - impossible
                        if (!(i == j))
                        {
                            countj = countj + 1;

                            //Set Rank
                            arrayPos = primes[i] * primes[i] * primes[i] * primes[i] * primes[j];

                            temporaryRank = 10 + (157 - (((counti - 1) * 12) + countj));

                            ranks[arrayPos] = temporaryRank;
                        }
                    }
                }


                //FULL HOUSE = 167 to 322

                counti = 0;

                for (i = 2; i < 15; i++)
                {
                    counti = counti + 1;
                    countj = 0; //so we know real rank of j (as skips one)

                    for (j = 2; j < 15; j++)
                    {

                        //Check 5th card is not 4th card - impossible
                        if (!(i == j))
                        {
                            countj = countj + 1;

                            //Set Rank
                            arrayPos = primes[i] * primes[i] * primes[i] * primes[j] * primes[j];

                            temporaryRank = 166 + (157 - (((counti - 1) * 12) + countj));

                            //Make sure dont overwrite higher hand rank
                            if (ranks[arrayPos] == 0) ranks[arrayPos] = temporaryRank;
                        }
                    }
                }


                //STRAIGHT = 1600 to 1609

                int p = 0; //just stores the prime to use

                //Do first 9 straights
                for (i = 1; i < 10; i++)
                {

                    snumber = 1;
                    for (j = 0; j < 5; j++)
                    {
                        p = 15 - i - j;
                        snumber = snumber * primes[p];
                        //Console.WriteLine("prime : " + p.ToString() + " = " + primes[p].ToString());
                    }

                    if (ranks[snumber] == 0) ranks[snumber] = (int)(i + 1599);

                }
                //Now special case of low ace
                snumber = primes[14] * primes[2] * primes[3] * primes[4] * primes[5];
                if (ranks[snumber] == 0) ranks[snumber] = 1609;


                //Count
                int c;


                //THREE OF A KIND = 1610 to 2467
                snumber = 0;
                truecount = 0; //true count counts through both card loops and gives the real step in ranking

                //Roll through each card
                for (c = 14; c > 1; c--)
                {
                    //Inverted loop so we get the correct ranking order Aces through to 2s my b*****s!


                    for (i = 14; i > 2; i--)

                    //Count down from Aces to thress (as by 2s we have already covered every option
                    {
                        //Check not equal to c
                        if (i == c)
                        {
                            //Do nothing (This has been taken out of check in brackets below to save a call to array
                        }
                        else
                        {
                            for (j = i - 1; j > 1; j--)
                            {
                                //pre calculate array space
                                snumber = primes[c] * primes[c] * primes[c] * primes[i] * primes[j];
                                //Ensure this is a feasible hand
                                if ((c == j) || (i == j) || (ranks[snumber] != 0))
                                {
                                    //Don't do anything or add to the count
                                }
                                else
                                {

                                    //Count from one below i down to 2 (as all above i will have been done
                                    truecount = truecount + 1; //Sets up the rank, first is one, loving it
                                    ranks[snumber] = 1609 + truecount;
                                }
                            }
                        }
                    }
                }




                //TWO PAIR = 2468 to 3325
                //Roll through two pair combos and change the last card
                snumber = 0;
                truecount = 0; //true count counts through both card loops and gives the real step in ranking

                //COunt 
                int c1;
                int c2;
                int c3;
                int c4;
                int c5;

                //Roll through each possible two pairs
                //Inverted loop so we get the correct ranking order Aces through to 2s
                for (c1 = 14; c1 > 2; c1--)
                {
                    for (c2 = c1 - 1; c2 > 1; c2--)
                    {
                        //CHeck they not the same
                        if (c1 != c2)
                        {
                            //Roll the one final card
                            for (i = 14; i > 1; i--)
                            {
                                snumber = primes[c1] * primes[c1] * primes[c2] * primes[c2] * primes[i];
                                if ((c1 == i) || (c2 == i) || ranks[snumber] != 0)
                                {
                                    //Do Nothing
                                }
                                else
                                {
                                    //We have the next rank of card, add one to true count
                                    truecount = truecount + 1;
                                    //Let's rank that son of a b***h
                                    ranks[snumber] = 2467 + truecount;
                                }
                            }
                        }
                    }
                }


                //ONE PAIR = 3326 to 6185
                //SO mother f****r let's roll -  THROUGH all one pairs and all other s****y combos
                snumber = 0;
                truecount = 0; //true count counts through both card loops and gives the real step in ranking

                //Roll through each possible two pairs
                //Inverted loop so we get the correct ranking order Aces through to 2s
                for (c = 14; c > 1; c--)
                {
                    for (c1 = 14; c1 > 3; c1--)
                    {
                        //Check not same already
                        if (c != c1)
                        {
                            for (c2 = c1 - 1; c2 > 2; c2--)
                            {
                                if ((c != c2) && (c1 != c2))
                                {
                                    for (c3 = c2 - 1; c3 > 1; c3--)
                                    {
                                        snumber = primes[c] * primes[c] * primes[c1] * primes[c2] * primes[c3];
                                        if ((c != c3) && (c3 != c1) && (c3 != c2) && (ranks[snumber] == 0))
                                        {
                                            //Sorry this check was just the inverse of using OR |
                                            //just started using AND &&, but does same s**t
                                            //COUNT UP
                                            truecount = truecount + 1;
                                            ranks[snumber] = 3325 + truecount;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }


                // HIGH CARD = 6186 to 7462
                snumber = 0;
                truecount = 0;

                //Bit intensive but - same as the pair above, but its pre calc'd table so f**k it
                //Simple, just roll all 5 cards, check none the same as before, then check not already a used rank
                //then set rank and rot on.
                for (c1 = 14; c1 > 5; c1--)
                {
                    for (c2 = c1 - 1; c2 > 4; c2--)
                    {
                        if (c1 != c2)
                        {
                            for (c3 = c2 - 1; c3 > 3; c3--)
                            {
                                if ((c3 != c2) && (c3 != c1))
                                {
                                    for (c4 = c3 - 1; c4 > 2; c4--)
                                    {
                                        if ((c4 != c3) && (c4 != c2) && (c4 != c1))
                                        {
                                            for (c5 = c4 - 1; c5 > 1; c5--)
                                            {
                                                snumber = primes[c1] * primes[c2] * primes[c3] * primes[c4] * primes[c5];

                                                if ((c5 != c4) && (c5 != c3) && (c5 != c2) && (c5 != c1) && (ranks[snumber] == 0))
                                                {

                                                    truecount = truecount + 1;
                                                    ranks[snumber] = 6185 + truecount;
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }



            }//ENd of Method calculate ranks by Card Value
        //==========================================================================================================================================================



        //CALCULATE HAND RANKS BY FLUSH (FLUSH RANKS) - POPULATES OUT FLUSH RANK TABLE 
        //==========================================================================================================================================================
        private static void CalculateHandRanksByFlush(ref int[] ranks, ref int[] primes)
        {
            //Ok now all i need to do is work out is populate straight flush and then all other ranks, basicallu like having a high card!

            //THere are 10 straight flush, with the best being ROYAL FLUSH
            //So this is 1 to 10..... (Same code as straights)
            //Then there are 1277 flushes, which are the same as high cards (AS YOU CANNOT HAVE PAIRS ETC IN FLUSH!!!)

            /* 
             * STRAIGHT FLUSH = 1 to 10 
             * FOUR OF A KIND = 11 to 166(Checked for from other table)
             * FULL HOUSE = 167 to 322(Checked for from other table)
             * FLUSH = 323 to 1599 
             * STRAIGHT = 1600 to 1609 (Checked for from other table)
             * THREE OF A KIND = 1610 to 2467 (Checked for from another table)
             * TWO PAIR = 2468 to 3325 (Checked for from another table)
             * ONE PAIR = 3326 to 6185 (Checked for from another table)
             * HIGH CARD = 6186 to 7462( Checked for from another table)
            */

            //CHECK FOR STRAIGHT FLUSH
            //STRAIGHT = 1 to 10

            int p = 0; //just stores the prime to use
            int snumber = 0;

            int i;
            int j;
            int c1;
            int c2;
            int c3;
            int c4;
            int c5;


            //Do first 9 straights
            for (i = 1; i < 10; i++)
            {

                snumber = 1;
                for (j = 0; j < 5; j++)
                {
                    p = 15 - i - j;
                    snumber = snumber * primes[p];
                    //Console.WriteLine("prime : " + p.ToString() + " = " + primes[p].ToString());
                }

                if (ranks[snumber] == 0) ranks[snumber] = i;

            }
            //Now special case of low ace
            snumber = primes[14] * primes[2] * primes[3] * primes[4] * primes[5];
            if (ranks[snumber] == 0) ranks[snumber] = 10;


            //CHECK FOR HIGH CARD ESQ STRAIGHT
            // FLUSH = 323 to 1599
            snumber = 0;
            int truecount = 0;

            //Bit intensive but - same as the pair above, but its pre calc'd table so f**k it
            //Simple, just roll all 5 cards, check none the same as before, then check not already a used rank
            //then set rank and rot on.
            for (c1 = 14; c1 > 5; c1--)
            {
                for (c2 = c1 - 1; c2 > 4; c2--)
                {
                    if (c1 != c2)
                    {
                        for (c3 = c2 - 1; c3 > 3; c3--)
                        {
                            if ((c3 != c2) && (c3 != c1))
                            {
                                for (c4 = c3 - 1; c4 > 2; c4--)
                                {
                                    if ((c4 != c3) && (c4 != c2) && (c4 != c1))
                                    {
                                        for (c5 = c4 - 1; c5 > 1; c5--)
                                        {
                                            snumber = primes[c1] * primes[c2] * primes[c3] * primes[c4] * primes[c5];

                                            if ((c5 != c4) && (c5 != c3) && (c5 != c2) && (c5 != c1) && (ranks[snumber] == 0))
                                            {
                                                truecount = truecount + 1;
                                                ranks[snumber] = 322 + truecount;
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }

        }//End of Rank by Fush Method
        //==========================================================================================================================================================
    }
}
