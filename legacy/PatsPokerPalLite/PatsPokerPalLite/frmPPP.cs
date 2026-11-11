using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace PatsPokerPal
{
    public partial class frmPPP : Form
    {
        //========================================================================================================================================================

        //WELCOME TO PATSPOKERPALLITE - RANDOM WALK POKER ODDS CALCULATOR WITH HAND RECOGNITION

        //========================================================================================================================================================

        //VARIABLES
        //====================================================

        //MAX INTEGER SIZE 2147483647 
        public const int MAXINTEGERSIZE = 2147483647;

        //Declare my stop watch
        public System.Diagnostics.Stopwatch Timer = new System.Diagnostics.Stopwatch();
        public int LoopTime = 100; //Number milliseconds program will loop for
        public double elasped_TIME = 0;
        public int numDecimalPlaces = 2;
        public int handCountPerTiming = 0;
        public int HandCOuntTimesNumOpps = 0;
        public int CardToStartFrom = 0;
        public int CardAnimationSpeed = 35;
        public int CardAnimationSpeed2 = 10;

        //Interface Variables
        public bool isMouseOverDeck = false;

        //Program Control
        public bool isRunning;
        public bool frmClosing = false;
        public bool boolCalcNow = false; //If Continuous Calc not used then this contols if calc or not
        public bool Flipping = false; //if slipping dont do s**t

        public bool boolCurrentlyCalculating = false;

        //IMPORTANT - STATE JSUT CHANGED IS WHEN AN EFFECT HAS HAPPENED THAT REQUIRES A RECALCULATION
        public bool boolSTATEJUSTCHANGED = true; //True So it does its job on startup

        public bool justChangedContCalc = false; //This just tracks if we have only just changed our cont calc choice

        //CARD ARRAY - WHICH CARDS ARE IN USE
        public bool[,] boolCardsUsed;
        public bool[,] boolCardsUsedProbability; //Keeps the packs of card selected and the randomness seperate

        //Mouse Position
        public int mouseX;
        public int mouseY;
        //Position on Deck
        public int deckX;
        public int deckY;
        //Rank and Suit of DeckCard Hovering over
        public int deckSelectedRank;
        public int deckSelectedSuit;
        public int lastdeckSelectedRank;
        public int lastdeckSelectedSuit;

        //int array to hold which card is selected
        public int numSelectedCard = 2;  //Start on Players first card
        public bool boolCardSelected = false; //To use so we dont have to update the borders every time
        
        //Bool to use temp for doing hand checks
        public bool tempBool = false;
        public int tempInt = 0; //Used in various places for random calculations
        public int tempInt2 = 0;
        public int tempInt3 = 0;
        public double tempDouble = 0;
       
        public int tempPRank = 0;//HOld temp rank of Player
        public int tempORank = 0;//HOld temp rank of Opp/Accomp
        public int tempRank = 0;//HOld temp rank of Opp (will be replaced with the best rank each time a new hand is dealt)

        public int z; //Countzng Variable

        public int highRank = 10000;// Holds the highest rank obtained so far

        //int Array to hold the values of the selected cards
        public int[,] CardArray; //This is initialised in the constructor of this form

        //All dem fancy graphics
        //====================================================================================================================
        //Graphics GDI object
        public Graphics g;
        public Graphics g2;
        //Bitmap to use to copy card stuff over
        public Bitmap bmpCard1;
        public Bitmap bmpCard2;
        public Bitmap bmpCard3;
        public Bitmap bmpCard4;
        public Bitmap bmpCard5;
        public Bitmap bmpCard6;
        public Bitmap bmpCard7;
        public Bitmap bmpCard8;
        public Bitmap bmpCard9;
        //Decks of cards
        public Bitmap bmpCardDeckDark;
        public Bitmap bmpCardDeckLight;
        public Bitmap bmpCardDeckGrey;

        public Bitmap bmpCurrentDeck;
        //Back of Cards
        public Bitmap bmpCardBackDark;
        public Bitmap bmpCardBackLight;
        public Bitmap bmpCardBackGrey;

        //Keeping Track of Cards you hover over
        public int LastCardSuit = 5;
        public int LastCardRank = 13;
        public int CurrentCardSuit = 5;
        public int CurrentCardRank = 13;

        public int ShiftRank;
        //====================================================================================================================


        //LOGIC AND PROGRAM_STATE DEFINITION VARIABLES AND CONSTANTS

        /*The Program will calculate three types of poker game and these states will have indexed numbers for program routing
         * 
         * Poker_Game_Setup_State
         * ----------------------
         * 
         * PLAYER ON OWN - 1 : This just gives pure odds of hands, and therefore no odds of winning. No hands on board should give monecarlo hand accuracy from wiki
         * PLAYER + NUMBERED OPPONENTS - 2 : This is usual method of play, with 1 to many opponent players
         * PLAYER + OPPONENT - 3 : Heads Up Play, of no use unless messing around
         * PLAYER + ACCOMPLICE + NUMBERED OPPONENTS - 4 : If two people are sat at same table can do a bit of sneaky odds calculation
         * 
         * Poker_Hand_Stage_Completeness
         * -----------------------------
         * 
         * There are FIVE distinct stages at which a game can be calculated
         * 
         * NO CARDS - 0
         * HANDS DEALT - 1
         * FLOP DEALT - 2
         * TURN CARD - 3
         * RIVER CARD - 4
         * 
         * The program will look at the highest stage that has cards present and will not calculate odds until all stages up to that have been 
         * completed in terms of chosen cards. Once the cards are filled the program will calculate odds based on the un-filled stages
         * being drawn at random via montecarlo method (if your lucky i might add my exact odds calculator for the Turn and River, but we'll see!)
         * 
         * 
         * */

        public int Poker_Game_Setup_State;
        public bool[] Poker_Hand_Stage_Used;
        public bool[] Poker_Hand_Stage_Complete;
        public int Top_Hand_Stage;
        public bool boolSetUpToGo = false;
        public bool boolSetUpIsComplete = false;
        public int intFlushSuit;
        public bool boolReturnedFlush = false;

        //Ranker Object
        public PokerHandRanker Ranker;
        //Namer Object
        public HandNamer Namer;

        //Hands to send PokerRankCalculator
        //HOW THE METHOD CALCULATEHANDRANK() ACCEPTS 7 CARDS AND RETURNS RANK AND 5 CARDS IN ARRAYS 
        int[,] HandOfSevenCards = new int[7, 2]; //So two dimensional array, basically holding Card Value and Suit (NOT USED REALLY)
        int[,] HandOfFiveCards = new int[5, 2]; //SO this will eventually hold the best 5 cards out of seven (USED IN EVERY HAND RANKER! IMPORTANT!!!)
     
        //Game states
        public const int LOAN = 1;
        public const int SINGLE = 2;
        public const int HEADSUP = 3;
        public const int ACCOMPLICE = 4;

        //Hand Stages
        public const int NONE = 0;
        public const int HANDS = 1;
        public const int FLOP = 2;
        public const int TURN = 3;
        public const int RIVER = 4;


        //PROBABILITY VARIABLES
        public int[] PlayerHandCounts = new int[7463]; //Ive added on an extra one so that dont have to minus one each time
        public int[] OppAccompHandCounts = new int[7463];
        public int[] OppHandCounts = new int[7463];
        public int[] PlayerResults = new int[4]; //0 for win, 1, for draw and 2 for lose, 3 for DrawWin
        public int[] OppAccompResults = new int[4]; //0 for win, 1, for draw and 2 for lose, 3 for DrawWin
        public int[] OppResults = new int[3]; //0 for win, 1, for draw and 2 for lose

        public int handCount = 0; //To Count the number of hands played

        //For Top Hand Stuff
        public string topP1Hand;
        public double topP1Perc = 0;
        public string topP2Hand;
        public double topP2Perc=0;
        public string topOpHand;
        public double topOpPerc = 0;

        //Random thingy
        public FastRandom RND = new FastRandom();
        //public Random RND = new Random();


        //Now the arrays that hold the randomly generated hands
        public int[,] Player7Cards = new int[7, 2];
        public int[,] OppAccomp7Cards = new int[7, 2];
        public int[,] Opp7Cards = new int[7, 2];

        //Now to store the opp cards that have been used so can reset them at the end (Max of 9 opponenets)
        public int[,] AllOppCards = new int[63, 2]; //Remember will only be reseting the ones that the players hands dont use so this is just a number of cards
        public int countOppCardsOut = 0;            //with a count


        //ODDS HOLDING VARIABLES
        public double playerOdds_Straight_Flush = 0.0;
        public double playerOdds_Four_Of_A_Kind = 0.0;
        public double playerOdds_Full_HOuse = 0.0;
        public double playerOdds_Flush = 0.0;
        public double playerOdds_Straight = 0.0;
        public double playerOdds_Three_Of_A_Kind = 0.0;
        public double playerOdds_Two_Pair = 0.0;
        public double playerOdds_Pair = 0.0;
        public double playerOdds_High_Card = 0.0;

      
        public double oppaccompOdds_Straight_Flush = 0.0;
        public double oppaccompOdds_Four_Of_A_Kind = 0.0;
        public double oppaccompOdds_Full_HOuse = 0.0;
        public double oppaccompOdds_Flush = 0.0;
        public double oppaccompOdds_Straight = 0.0;
        public double oppaccompOdds_Three_Of_A_Kind = 0.0;
        public double oppaccompOdds_Two_Pair = 0.0;
        public double oppaccompOdds_Pair = 0.0;
        public double oppaccompOdds_High_Card = 0.0;

        public double oppOdds_Straight_Flush = 0.0;
        public double oppOdds_Four_Of_A_Kind = 0.0;
        public double oppOdds_Full_HOuse = 0.0;
        public double oppOdds_Flush = 0.0;
        public double oppOdds_Straight = 0.0;
        public double oppOdds_Three_Of_A_Kind = 0.0;
        public double oppOdds_Two_Pair = 0.0;
        public double oppOdds_Pair = 0.0;
        public double oppOdds_High_Card = 0.0;

        public int countOfAllHands = 0; //a double equiv of the integer to make the maths quicker

        //PLAYER COUNTS

        //Integers to help with counting of hand types
        public int pSF = 0; //STRAIGHT FLUSH = 1 to 10
        public int pFK = 0; //FOUR OF A KIND = 11 to 166
        public int pFH = 0; //FULL HOUSE = 167 to 322
        public int pFL = 0; //FLUSH = 323 to 1599
        public int pST = 0; //STRAIGHT = 1600 to 1609
        public int pTK = 0; //THREE OF A KIND = 1610 to 2467
        public int pTP = 0; //TWO PAIR = 2468 to 3325
        public int pOP = 0; //ONE PAIR = 3326 to 6185
        public int pHC = 0; //HIGH CARD = 6186 to 7462

        //OPPACCOMP COUNTS

        //Integers to help with counting of hand types
        public int aSF = 0; //STRAIGHT FLUSH = 1 to 10
        public int aFK = 0; //FOUR OF A KIND = 11 to 166
        public int aFH = 0; //FULL HOUSE = 167 to 322
        public int aFL = 0; //FLUSH = 323 to 1599
        public int aST = 0; //STRAIGHT = 1600 to 1609
        public int aTK = 0; //THREE OF A KIND = 1610 to 2467
        public int aTP = 0; //TWO PAIR = 2468 to 3325
        public int aOP = 0; //ONE PAIR = 3326 to 6185
        public int aHC = 0; //HIGH CARD = 6186 to 7462

        //OPP COUNTS

        //Integers to help with counting of hand types
        public int oSF = 0; //STRAIGHT FLUSH = 1 to 10
        public int oFK = 0; //FOUR OF A KIND = 11 to 166
        public int oFH = 0; //FULL HOUSE = 167 to 322
        public int oFL = 0; //FLUSH = 323 to 1599
        public int oST = 0; //STRAIGHT = 1600 to 1609
        public int oTK = 0; //THREE OF A KIND = 1610 to 2467
        public int oTP = 0; //TWO PAIR = 2468 to 3325
        public int oOP = 0; //ONE PAIR = 3326 to 6185
        public int oHC = 0; //HIGH CARD = 6186 to 7462


        //Check box images
        public Image[] CheckBoxImages;
        public Bitmap bmpCheckOne;
        public Bitmap bmpCheckTwo;
        public Bitmap bmpCheckThree;
        public Bitmap bmpCheckFour;
        
        //CheckBoxBools
        public bool chkSecondPlayer = false;
        public bool chkSecondAccomp = false;
        public bool boolContCalc = false;

        //========================================================================================================================================================
 
        //PPPLITE FORM CONSTRUCTOR
        //===========================================================

        public frmPPP()
        {
            InitializeComponent();

            //Ensure Program is Running
            isRunning = false;

            //Initialize the card array [0-8 as in the cards, then we have 0 as rank and 1 as suit
            CardArray = new int[9, 2];

            //Initialise them all to 13 and 4 (No Rank, No Suit}
            for (int i = 0; i < 9; i++)
            {
                CardArray[i, 0] = 13;
                CardArray[i, 1] = 4;
            }

            //Set all the cardsused to false
            boolCardsUsed = new bool[13, 4];
            boolCardsUsedProbability = new bool[13, 4];

            SetAllboolCardsUsedToFalse();

            //Initilize the Bitmap used to copy stuff over
            bmpCard1 = new Bitmap(34, 47);
            bmpCard2 = new Bitmap(34, 47);
            bmpCard3 = new Bitmap(34, 47);
            bmpCard4 = new Bitmap(34, 47);
            bmpCard5 = new Bitmap(34, 47);
            bmpCard6 = new Bitmap(34, 47);
            bmpCard7 = new Bitmap(34, 47);
            bmpCard8 = new Bitmap(34, 47);
            bmpCard9 = new Bitmap(34, 47);

            //Decks of cards
            bmpCardDeckDark= new Bitmap(430, 185);
            bmpCardDeckLight = new Bitmap(430, 185);
            bmpCardDeckGrey = new Bitmap(430, 185);

            bmpCardDeckDark = (Bitmap)Bitmap.FromFile(Application.StartupPath +"\\Images\\PackDark.bmp");
            bmpCardDeckLight = (Bitmap)Bitmap.FromFile(Application.StartupPath + "\\Images\\PackLight.bmp");
            bmpCardDeckGrey = (Bitmap)Bitmap.FromFile(Application.StartupPath + "\\Images\\PackGrey.bmp");

            bmpCurrentDeck = new Bitmap(430, 185);

            //Back of Cards
            bmpCardBackDark = new Bitmap(34, 47);
            bmpCardBackLight = new Bitmap(34, 47);
            bmpCardBackGrey = new Bitmap(34, 47);

            bmpCardBackDark =(Bitmap)Bitmap.FromFile(Application.StartupPath +"\\Images\\Boring Back of Card.png");
            bmpCardBackLight = (Bitmap)Bitmap.FromFile(Application.StartupPath + "\\Images\\Boring Back of Card Light.png");
            bmpCardBackGrey = (Bitmap)Bitmap.FromFile(Application.StartupPath + "\\Images\\Boring Back of Grey.png");

            //Cant do below as seems to reference
            //bmpCurrentDeck = bmpCardDeckGrey;
            g2 = Graphics.FromImage(bmpCard1);
            g = Graphics.FromImage(bmpCurrentDeck);
            g.DrawImage(bmpCardDeckDark, new Rectangle(0, 0, 430, 185), 0, 0, 430, 185, GraphicsUnit.Pixel);

            //Load up basic card background
            picCardPack.Image = (Image)bmpCurrentDeck;

            //Set up check box

            CheckBoxImages = new Image[3];

            bmpCheckOne = (Bitmap)Bitmap.FromFile(Application.StartupPath + "\\Images\\CheckTick.png");
            bmpCheckTwo = (Bitmap)Bitmap.FromFile(Application.StartupPath + "\\Images\\CheckCross2.png");
            //bmpCheckThree = (Bitmap)Bitmap.FromFile(Application.StartupPath + "\\Images\\CheckThree.png");
            //bmpCheckThree = (Bitmap)Bitmap.FromFile(Application.StartupPath + "\\Images\\CheckFour.png");

            CheckBoxImages[0] = (Image)bmpCheckOne;
            CheckBoxImages[1] = (Image)bmpCheckTwo;
            //CheckBoxImages[2] = (Image)bmpCheckThree;
            //CheckBoxImages[3] = (Image)bmpCheckFour;
        

            //Set up Hand Stage Bit
            Poker_Hand_Stage_Complete = new bool[5];
            Poker_Hand_Stage_Used = new bool[5];
            for (int i = 0; i < 5; i++)
            {
                Poker_Hand_Stage_Complete[i] = false;
                Poker_Hand_Stage_Used[i] = false;
            }

            //Make sure borders are invisible
            border1.Visible = false;
            border2.Visible = false;
            border3.Visible = false;
            border4.Visible = false;
            border5.Visible = false;
            border6.Visible = false;
            border7.Visible = false;
            border8.Visible = false;
            border9.Visible = false;


            //==============================================================
            //Set up Poker Hand Ranking & Naming
            Ranker = new PokerHandRanker();
            Namer = new HandNamer();
            //==============================================================

        }


        //========================================================================================================================================================


        //PPPLITE FORM CONTROL EVENTS
        //===========================================================


        private void frmPPPlite_FormClosing(object sender, FormClosingEventArgs e)
        {
            //On Closing tell program that the form has closed
            frmClosing = true;
        }


        private void frmPPPlite_MouseMove(object sender, MouseEventArgs e)
        {
            //Now we want to return out screen cordinates to a global variable as we will use this alot in the program
            mouseX = e.X;
            mouseY = e.Y;
        }

        //OBJECT CONTROL EVENTS
        //===========================================================


        private void picCardPack_MouseMove(object sender, MouseEventArgs e)
        {
            if (!Flipping)
            {
                //When the mouse moves over the deck I want to know that I can choose a card
                isMouseOverDeck = true;

                //Let's Look at the position we have the mouse at (Remeber gives position on deck form position)
                mouseX = e.X + picCardPack.Location.X;
                mouseY = e.Y + picCardPack.Location.Y;
                //Update Deck Position (Just need to give the mouse over position)
                deckX = e.X;
                deckY = e.Y;

                //Lets put Rank and Suit
                CalculateCardMouseOverOnDeck(deckX, deckY, picCardPack.Width, picCardPack.Height, ref deckSelectedRank, ref deckSelectedSuit);



                //This does the real rank and suit (as the one above is shifted, i want to know just the real reference number
                CurrentCardSuit = deckSelectedSuit; //CURRENT CARD IS THE REAL CARD NUMBER AND DECK SELECTED RANK IS SHIFTED (SHIFTED IN CALCULATE MOUSE)
                CurrentCardRank = deckSelectedRank;
                //Re Wrap this around to get real coords
                CurrentCardRank++;
                if (CurrentCardRank > 12) CurrentCardRank = 0;

                // DONT DO ANYTHIGN IF OVER A DUD CARD
                if (!boolCardsUsed[deckSelectedRank, deckSelectedSuit])
                {


                    //Set so drawing on our card pack
                    g = Graphics.FromImage(bmpCurrentDeck);

                    if ((LastCardRank == CurrentCardRank) && (LastCardSuit == CurrentCardSuit))
                    {
                        //On Same card its fine

                    }
                    else
                    {
                        //Make sure is not a nothing card
                        if (LastCardRank == 13) //From Set up or moved off the screen
                        {
                            //Add New Card
                            g.DrawImage(bmpCardDeckLight, new Rectangle(CurrentCardRank * 33, CurrentCardSuit * 46, 34, 47), CurrentCardRank * 33, CurrentCardSuit * 46, 34, 47, GraphicsUnit.Pixel);
                            //System.Diagnostics.Debug.WriteLine("Current Rank "+CurrentCardRank.ToString());
                        }
                        else
                        {
                            //Draw cards to back buffer bitmap
                            //Replace old card and add new card

                            // DONT DO ANYTHIGN IF OLD CARD IS A DUD CARD
                            if (!boolCardsUsed[lastdeckSelectedRank, lastdeckSelectedSuit])
                            {
                                g.DrawImage(bmpCardDeckDark, new Rectangle(LastCardRank * 33, LastCardSuit * 46, 34, 47), LastCardRank * 33, LastCardSuit * 46, 34, 47, GraphicsUnit.Pixel);
                                //System.Diagnostics.Debug.WriteLine("Last Rank " + LastCardRank.ToString());
                            }
                            g.DrawImage(bmpCardDeckLight, new Rectangle(CurrentCardRank * 33, CurrentCardSuit * 46, 34, 47), CurrentCardRank * 33, CurrentCardSuit * 46, 34, 47, GraphicsUnit.Pixel);
                            //System.Diagnostics.Debug.WriteLine("Current Rank "+CurrentCardRank.ToString());
                        }


                        //Make it paint 
                        picCardPack.Image = (Image)bmpCurrentDeck;
                        //picCardPack.Image = (Image)bmpCardDeckLight;
                    }
                    //Card has changed so store this as old card
                    LastCardRank = CurrentCardRank;
                    LastCardSuit = CurrentCardSuit;
                    lastdeckSelectedRank = deckSelectedRank;
                    lastdeckSelectedSuit = deckSelectedSuit;

                }

            }
        }

        private void picCardPack_MouseLeave(object sender, EventArgs e)
        {
            //When the mouse moves off over the deck I want to know that I cant choose a card
            isMouseOverDeck = false;

            if (!boolCardsUsed[lastdeckSelectedRank, lastdeckSelectedSuit])
            {
                //Set so drawing on our card pack
                g = Graphics.FromImage(bmpCurrentDeck);
                //Make the last card dark
                g.DrawImage(bmpCardDeckDark, new Rectangle(LastCardRank * 33, LastCardSuit * 46, 34, 47), LastCardRank * 33, LastCardSuit * 46, 34, 47, GraphicsUnit.Pixel);
                //System.Diagnostics.Debug.WriteLine("Last Rank " + LastCardRank.ToString());
                picCardPack.Image = (Image)bmpCurrentDeck;
                //Set last rank and suit to 13 and 4
            }
            LastCardRank = 13;
            LastCardSuit = 4;

        }

        //WHEN THE PLAYER PICKS ON A CARD ON THE PACK =========================
        private void picCardPack_Click(object sender, EventArgs e)
        {
            if (!Flipping)
            {
                //Make that card the type and rank its selected on (make sure not 9 as this is no card!)
                //RANK
                if (numSelectedCard < 9)
                {
                    //Check card is not in use
                    if (!boolCardsUsed[deckSelectedRank, deckSelectedSuit])
                    {
                        //Card is already in place then ensure is released
                        if (CardArray[numSelectedCard, 0] != 13)
                        {
                            boolCardsUsed[CardArray[numSelectedCard, 0], CardArray[numSelectedCard, 1]] = false;
                            ShiftRank = CardArray[numSelectedCard, 0] + 1;
                            if (ShiftRank > 12) ShiftRank = 0;
                            g = Graphics.FromImage(bmpCurrentDeck);
                            g.DrawImage(bmpCardDeckDark, new Rectangle(ShiftRank * 33, CardArray[numSelectedCard, 1] * 46, 34, 47),
                               ShiftRank * 33, CardArray[numSelectedCard, 1] * 46, 34, 47, GraphicsUnit.Pixel);
                            picCardPack.Image = (Image)bmpCurrentDeck;
                        }
                        CardArray[numSelectedCard, 0] = (int)deckSelectedRank;
                        CardArray[numSelectedCard, 1] = (int)deckSelectedSuit;
                        //Set card to used
                        boolCardsUsed[deckSelectedRank, deckSelectedSuit] = true;

                        //Now we need to make sure that the Image in the Selected Card picture box is the same as the one i just clicked
                        CopyImageToSelectedCard(numSelectedCard);

                        //Move selected on one each time
                        UpdateSelectedCard();

                        /*
                        numSelectedCard++;
                        if (numSelectedCard > 8)
                        {
                            //We go to 0 if opp selected and to 2 if not
                            if (chkSecondPlayer) numSelectedCard = 0;
                            else numSelectedCard = 2;
                        }
                        */

                        //Now that we have changed cards the state has just changed
                        boolSTATEJUSTCHANGED = true;
                        boolCardSelected = true; //Now that we've changed card run the code that updates the borders etc

                    }
                }

            }

        }
        //=====================================================================
        //WHEN THE PLAYER CHANGES SELECTION MUST MAKE THAT SELECTION LIGHTER IN COLOUR, SO THIS MAKES EM ALL DARK BEFORE THAT PROCESS
        private void MakeAllCardsDarkVersion()
        {
           
            if (chkSecondPlayer)
            {

                g2 = Graphics.FromImage(bmpCard1);
                if (CardArray[0, 0] != 13)
                {
                    ShiftRank = CardArray[0, 0]+1;
                    if (ShiftRank > 12) ShiftRank = 0;

                    g2.DrawImage(bmpCardDeckDark, new Rectangle(0, 0, 34, 47), ShiftRank * 33, CardArray[0, 1] * 46, 34, 47, GraphicsUnit.Pixel);
 
                }
                else g2.DrawImage(bmpCardBackDark, new Rectangle(0, 0, 34, 47), 0, 0, 34, 47, GraphicsUnit.Pixel);
                picOppCardOne.Image = (Image)bmpCard1;
            }
            else
            {
                picOppCardOne.Image = (Image)bmpCardBackGrey;
            }
            

            if (chkSecondPlayer)
            {

                g2 = Graphics.FromImage(bmpCard2);
                if (CardArray[1, 0] != 13)
                {

                    ShiftRank = CardArray[1, 0]+1;
                    if (ShiftRank > 12) ShiftRank = 0;

                    g2.DrawImage(bmpCardDeckDark, new Rectangle(0, 0, 34, 47), ShiftRank* 33, CardArray[1, 1] * 46, 34, 47, GraphicsUnit.Pixel);
      
                }
                else g2.DrawImage(bmpCardBackDark, new Rectangle(0, 0, 34, 47), 0, 0, 34, 47, GraphicsUnit.Pixel);
                picOppCardTwo.Image = (Image)bmpCard2;
            }
            else
            {
                picOppCardTwo.Image = (Image)bmpCardBackGrey;
            }
           

            g2 = Graphics.FromImage(bmpCard3);
            if (CardArray[2, 0] != 13)
            {

                ShiftRank = CardArray[2, 0]+1;
                if (ShiftRank > 12) ShiftRank = 0;

                g2.DrawImage(bmpCardDeckDark, new Rectangle(0, 0, 34, 47), ShiftRank * 33, CardArray[2, 1] * 46, 34, 47, GraphicsUnit.Pixel);
                
            }
            else g2.DrawImage(bmpCardBackDark, new Rectangle(0, 0, 34, 47), 0, 0, 34, 47, GraphicsUnit.Pixel);
            picPlayerCardOne.Image = (Image)bmpCard3;

            g2 = Graphics.FromImage(bmpCard4);
            if (CardArray[3, 0] != 13)
            {
                ShiftRank = CardArray[3, 0] + 1;
                if (ShiftRank > 12) ShiftRank = 0;

                g2.DrawImage(bmpCardDeckDark, new Rectangle(0, 0, 34, 47), ShiftRank * 33, CardArray[3, 1] * 46, 34, 47, GraphicsUnit.Pixel);
                
            }
            else g2.DrawImage(bmpCardBackDark, new Rectangle(0, 0, 34, 47), 0, 0, 34, 47, GraphicsUnit.Pixel);
            picPlayerCardTwo.Image = (Image)bmpCard4;

            g2 = Graphics.FromImage(bmpCard5);
            if (CardArray[4, 0] != 13)
            {
                ShiftRank = CardArray[4, 0] + 1;
                if (ShiftRank > 12) ShiftRank = 0;

                g2.DrawImage(bmpCardDeckDark, new Rectangle(0, 0, 34, 47), ShiftRank * 33, CardArray[4, 1] * 46, 34, 47, GraphicsUnit.Pixel);
                
            }
            else g2.DrawImage(bmpCardBackDark, new Rectangle(0, 0, 34, 47), 0, 0, 34, 47, GraphicsUnit.Pixel);
            picFlopCardOne.Image = (Image)bmpCard5;

            g2 = Graphics.FromImage(bmpCard6);
            if (CardArray[5, 0] != 13)
            {
                ShiftRank = CardArray[5, 0] + 1;
                if (ShiftRank > 12) ShiftRank = 0;

                g2.DrawImage(bmpCardDeckDark, new Rectangle(0, 0, 34, 47), ShiftRank*33, CardArray[5, 1] * 46, 34, 47, GraphicsUnit.Pixel);
                
            }
            else g2.DrawImage(bmpCardBackDark, new Rectangle(0, 0, 34, 47), 0, 0, 34, 47, GraphicsUnit.Pixel);
            picFlopCardTwo.Image = (Image)bmpCard6;

            g2 = Graphics.FromImage(bmpCard7);
            if (CardArray[6, 0] != 13)
            {
                ShiftRank = CardArray[6, 0] + 1;
                if (ShiftRank > 12) ShiftRank = 0;

                g2.DrawImage(bmpCardDeckDark, new Rectangle(0, 0, 34, 47), ShiftRank*33, CardArray[6, 1] * 46, 34, 47, GraphicsUnit.Pixel);
               
            }
            else g2.DrawImage(bmpCardBackDark, new Rectangle(0, 0, 34, 47), 0, 0, 34, 47, GraphicsUnit.Pixel);
            picFlopCardThree.Image = (Image)bmpCard7;
            
            g2 = Graphics.FromImage(bmpCard8);
            if (CardArray[7, 0] != 13)
            {
                ShiftRank = CardArray[7, 0] + 1;
                if (ShiftRank > 12) ShiftRank = 0;

                g2.DrawImage(bmpCardDeckDark, new Rectangle(0, 0, 34, 47), ShiftRank*33, CardArray[7, 1] * 46, 34, 47, GraphicsUnit.Pixel);
                
            }
            else g2.DrawImage(bmpCardBackDark, new Rectangle(0, 0, 34, 47), 0, 0, 34, 47, GraphicsUnit.Pixel);
            picTurnCard.Image = (Image)bmpCard8;

            g2 = Graphics.FromImage(bmpCard9);
            if (CardArray[8, 0] != 13)
            {
                ShiftRank = CardArray[8, 0] + 1;
                if (ShiftRank > 12) ShiftRank = 0;

                g2.DrawImage(bmpCardDeckDark, new Rectangle(0, 0, 34, 47), ShiftRank*33, CardArray[8, 1] * 46, 34, 47, GraphicsUnit.Pixel);
                
            }
            else g2.DrawImage(bmpCardBackDark, new Rectangle(0, 0, 34, 47), 0, 0, 34, 47, GraphicsUnit.Pixel);
            picRiverCard.Image = (Image)bmpCard9;
        }



        //WHEN THE PLAYER CLICKS CLEAR ALL =========================
        private void btnClearAll_Click(object sender, EventArgs e)
        {
            if (!Flipping)
            {
                boolSTATEJUSTCHANGED = true;
                numSelectedCard = 2;
                boolCardSelected = true;

                //Clear all numbers in the arrays
                for (int i = 0; i < 9; i++)
                {
                    CardArray[i, 0] = 13;
                    CardArray[i, 1] = 5;
                }

                //Set all bools of cards used to false
                SetAllboolCardsUsedToFalse();

                //Clear all picks

                if (chkSecondPlayer)
                {
                    picOppCardOne.Image = (Image)bmpCardBackDark;
                    picOppCardTwo.Image = (Image)bmpCardBackDark;
                }

                else
                {
                    picOppCardOne.Image = (Image)bmpCardBackGrey;
                    picOppCardTwo.Image = (Image)bmpCardBackGrey;
                }


                picPlayerCardOne.Image = (Image)bmpCardBackDark;
                picPlayerCardTwo.Image = (Image)bmpCardBackDark;

                picFlopCardOne.Image = (Image)bmpCardBackDark;
                picFlopCardTwo.Image = (Image)bmpCardBackDark;
                picFlopCardThree.Image = (Image)bmpCardBackDark;

                picTurnCard.Image = (Image)bmpCardBackDark;
                picRiverCard.Image = (Image)bmpCardBackDark;

                //Set the Pack Back to normal
                PackFlipShuffle();
                //g = Graphics.FromImage(bmpCurrentDeck);
                //g.DrawImage(bmpCardDeckDark, 0, 0, bmpCardDeckDark.Width, bmpCardDeckDark.Height);
                //picCardPack.Image = (Image)bmpCurrentDeck;
            }
      
        }

        //UPDATES THE SELECTED CARD
        private void UpdateSelectedCard()
        {
            /*
            numSelectedCard++;
            if (numSelectedCard > 8)
            {
                //We go to 0 if opp selected and to 2 if not
                if (chkSecondPlayer) numSelectedCard = 0;
                else numSelectedCard = 2;
            }
             */

            //If Greater than 
            if (numSelectedCard > 3) //Just count up as normal
            {
                numSelectedCard++;
                if (numSelectedCard > 8)
                {
                    if (chkSecondPlayer)
                    {
                        if (CardArray[2, 0] == 13) numSelectedCard = 2; //always back to player one
                        else
                        {
                            if (CardArray[3, 0] == 13) numSelectedCard = 3;
                            else
                            {
                                if (CardArray[0, 0] == 13) numSelectedCard = 0;
                                else
                                {
                                    if (CardArray[1, 0] == 13) numSelectedCard = 1;

                                    else numSelectedCard = 2;
                                }
                            }
                        }
                    }
                    else
                    {
                        if (CardArray[2, 0] == 13) numSelectedCard = 2;

                        else
                        {
                            if (CardArray[3, 0] == 13) numSelectedCard = 3;

                            else numSelectedCard = 2;
                        }
                    }



                }

            }

            else
            {
                if (chkSecondPlayer)
                {

                    tempInt = 0; //to count, once we have gone around enough can be sure no more are needed and move on
                    do
                    {
                        tempBool = false;

                        //If all cards are selected already then we are just going around again so be normal
                        //if not then have to fill in the blanks
                        if ((CardArray[0, 0] != 13) && (CardArray[1, 0] != 13) && (CardArray[0, 0] != 13) && (CardArray[2, 0] != 13) && (CardArray[3, 0] != 13) &&
                            (CardArray[4, 0] != 13) && (CardArray[5, 0] != 13) && (CardArray[6, 0] != 13) && (CardArray[7, 0] != 13) && (CardArray[8, 0] != 13))
                        {
                            switch (numSelectedCard)
                            {
                                case 0: numSelectedCard = 1;
                                    break;
                                case 1: numSelectedCard = 4;
                                    break;
                                case 2: numSelectedCard = 3;
                                    break;
                                case 3: numSelectedCard = 0;
                                    break;
                            }

                            tempBool = true;

                        }
                        else
                        {
                            switch (numSelectedCard)
                            {
                                case 0: numSelectedCard = 1;
                                    break;
                                case 1: numSelectedCard = 2;
                                    break;
                                case 2: numSelectedCard = 3;
                                    break;
                                case 3: numSelectedCard = 0;
                                    break;
                            }


                            if (CardArray[numSelectedCard, 0] == 13)
                            {
                                tempBool = true;
                                tempInt = 0;
                            }
                            else
                            {
                                tempInt++;
                            }

                            //To many times? can move on
                            if (tempInt > 4)
                            {
                                tempBool = true;
                                numSelectedCard = 4;
                            }

                        }
                    } while (!tempBool);

                }

                else
                {
                    //Single player just move on
                    numSelectedCard++;

                }
            }


        }

        //CLEARS JUST THE SELECTED CARD
        private void btnClearOne_Click(object sender, EventArgs e)
        {
            if (!Flipping)
            {
                if (numSelectedCard < 9)
                {

                    //Clear the number (Rank then Suit) but first make sure its not being used
                    if (CardArray[numSelectedCard, 0] != 13)
                    {
                        boolCardsUsed[CardArray[numSelectedCard, 0], CardArray[numSelectedCard, 1]] = false;
                        //Draw back the image
                        ShiftRank = CardArray[numSelectedCard, 0] + 1;
                        if (ShiftRank > 12) ShiftRank = 0;

                        g = Graphics.FromImage(bmpCurrentDeck);
                        g.DrawImage(bmpCardDeckDark, new Rectangle(ShiftRank * 33, CardArray[numSelectedCard, 1] * 46, 34, 47),
                            ShiftRank * 33, CardArray[numSelectedCard, 1] * 46, 34, 47, GraphicsUnit.Pixel);
                        picCardPack.Image = (Image)bmpCurrentDeck;

                    }
                    CardArray[numSelectedCard, 0] = 13;
                    CardArray[numSelectedCard, 1] = 5;


                    //Now that we have changed the state
                    boolSTATEJUSTCHANGED = true;

                    //Dont need the below as does it in UpdateCardBorders()
                    /*

                    switch (numSelectedCard)
                    {
                        case 0:
                            if (chkSecondPlayer)
                            {
                                picOppCardOne.Image = (Image)bmpCardBackDark;
                            }

                            else picOppCardOne.Image = (Image)bmpCardBackGrey;

                            break;
                        case 1:
                            if (chkSecondPlayer)
                            {
                                picOppCardTwo.Image = (Image)bmpCardBackDark;
                            }

                            else picOppCardTwo.Image = (Image)bmpCardBackGrey;
                            break;
                        case 2:
                            picPlayerCardOne.Image = (Image)bmpCardBackDark;
                            break;
                        case 3:
                            picPlayerCardTwo.Image = (Image)bmpCardBackDark;
                            break;
                        case 4:
                            picFlopCardOne.Image = (Image)bmpCardBackDark;
                            break;
                        case 5:
                            picFlopCardTwo.Image = (Image)bmpCardBackDark;
                            break;
                        case 6:
                            picFlopCardThree.Image = (Image)bmpCardBackDark;
                            break;
                        case 7:
                            picTurnCard.Image = (Image)bmpCardBackDark;
                            break;
                        case 8:
                            picRiverCard.Image = (Image)bmpCardBackDark;
                            break;
                        default: //Do nothing, could put mshbox in b**t f**k it
                            break;

                    }
                    */
                    //Make card seelected so run teh highlight code
                    boolCardSelected = true;
                }
            }
        }

     


        private void picOppCardOne_Click(object sender, EventArgs e)
        {

            if (chkSecondPlayer)
            {
                numSelectedCard = 0;
                boolCardSelected = true;
            }

        }

        private void picOppCardTwo_Click(object sender, EventArgs e)
        {

            if (chkSecondPlayer)
            {
                numSelectedCard = 1;
                boolCardSelected = true;
            }
          
        }

        private void picPlayerCardOne_Click(object sender, EventArgs e)
        {
            numSelectedCard = 2;
            boolCardSelected = true;

        }

        private void picPlayerCardTwo_Click(object sender, EventArgs e)
        {
            numSelectedCard = 3;
            boolCardSelected = true;
        }

        private void picFlopCardOne_Click(object sender, EventArgs e)
        {
            numSelectedCard = 4;
            boolCardSelected = true;
        }

        private void picFlopCardTwo_Click(object sender, EventArgs e)
        {
            numSelectedCard = 5;
            boolCardSelected = true;
        }

        private void picFlopCardThree_Click(object sender, EventArgs e)
        {
            numSelectedCard = 6;
            boolCardSelected = true;
        }

        private void picTurnCard_Click(object sender, EventArgs e)
        {
            numSelectedCard = 7;
            boolCardSelected = true;
        }


        private void picRiverCard_Click(object sender, EventArgs e)
        {
            numSelectedCard = 8;
            boolCardSelected = true;
        }

        private void numNumberOpponents_EnabledChanged(object sender, EventArgs e)
        {
            //When ever you change the enabled status of the opponent number choice it resets to zero
            //numNumberOpponents.Value = 0;
            //Removed as is not good functionality
        }

        private void numNumberOpponents_ValueChanged(object sender, EventArgs e)
        {
            //Now that we have changed the number of players the state has just changed
            boolSTATEJUSTCHANGED = true;
            //Ensure thats not going above 9
            if(numNumberOpponents.Value>9)numNumberOpponents.Value=9;
        }

     
        //CLICKING THE CALCULATE BUTTON!
        private void btnContCalc_Click(object sender, EventArgs e)
        {
            //Ok so just switch CalcNow and the Text on the button as required
            if (boolCalcNow)
            {
                //This is a stop request so
                boolCalcNow = false;
                btnContCalc.Text = "Calculate";
            }
            else
            {
                //This is a begin request so
                boolCalcNow = true;
                btnContCalc.Text = "Halt";
            }
        }

     
        //========================================================================================================================================================


        //MAIN PROGRAM CONTROL LOOP
        //===========================================================
        public void MainControlLoop()
        {
            //Set that the Program has started!
            isRunning = true;
            boolCurrentlyCalculating = false;

            //Update the borders to get the first selected
            UpdateCardBorders();
      
            do //MAIN LOOP
            {

                //IF SOMETHING HAS CHANGED THEN WE RE SETUP THE VARIABLES
                if (boolSTATEJUSTCHANGED)
                {
                    //Something has changed so re-check and reset all variables for the ODDS
                    boolSTATEJUSTCHANGED = false;
                    //Make sure set up is not complete
                    boolSetUpIsComplete = false;

                    //CHECKING THE GAME STATE AND HAND STAGES
                    CalculateGameState(); //This must be done first, as the one below relies on its result
                    CalculateTopStageAndCompleteness();
                    MakeWinLoseDrawBoxesShow();
                    //System.Diagnostics.Debug.WriteLine("F*****G WORK!");


                    //Update Test labels
                  
                    lblPokerState.Text = ConvertGameStateToString(Poker_Game_Setup_State) + ": " + ConvertHandStageToString(Top_Hand_Stage);
                    if (boolSetUpToGo)
                        lblComplete.Text = "Yes";
                    else lblComplete.Text = "No - Incomplete Stages";

                    //Now only run set up and get into it if the whole thing is working
                    if (boolSetUpToGo)
                    {
                        //SET UP THE CONDITIONS FOR THE ODDS CALCULATOR TO WORK OUT
                        RunOddsSetup();
                    }

                }
 
                //NOW TO DECIDE IF CAN CURRENTLY CALCULATE OR NOT
                if (boolContCalc)
                {
                    if (boolSetUpIsComplete)
                    {
                        boolCurrentlyCalculating = true;
                    }
                    else boolCurrentlyCalculating = false;
                }
                else
                {
                    //now the button changes boolcalc now so lets look at that
                    if (boolCalcNow)
                    {
                        if (boolSetUpIsComplete)
                        {
                            boolCurrentlyCalculating = true;
                        }
                        else boolCurrentlyCalculating = false;
                    }
                    else boolCurrentlyCalculating = false;
                }

                //IF CHECK IF WE ARE OK TO KEEP CALCULATING AND DO SO (STILL NEED TO SET THIS VARIABLE TO TRUE - doesnt yet)
                if (boolCurrentlyCalculating)
                {//Do not go past max integer size of 2147483647 
                    if (handCount >= MAXINTEGERSIZE)
                    {
                        this.Text = "MAX INTEGER SIZE RECHED";
                        //Do Nothing, do not reset as dont want to miss our result if we get there!
                    }
                    else
                    {
                        RunStepCalculation();

                       CalculateHandOdds();
                    }
                }


                //Update the Labels
                UpdateFormLabels();

             



                //::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::
                /*


                //Update Mouse Position Coordinates
                lblFrmX.Text = mouseX.ToString();
                lblFrmY.Text = mouseY.ToString();
                //UPdate card selected
                lblNumCardSelected.Text = numSelectedCard.ToString();

                //check the on off deck thing
                if (isMouseOverDeck) lblMouseOnDeck.Text = "Yes";
                else lblMouseOnDeck.Text = "No";

                //Update Deck information if over deck
                if (isMouseOverDeck)
                {
                    lblDeckX.Text = deckX.ToString();
                    lblDeckY.Text = deckY.ToString();

                    lblRank.Text = deckSelectedRank.ToString();
                    lblSuit.Text = deckSelectedSuit.ToString();

                }
                else
                {
                    //Not on Deck
                    lblDeckX.Text = "#";
                    lblDeckY.Text = "#";
                    lblRank.Text = "#";
                    lblSuit.Text = "#";
                }


                //Drawing teh selected cards information onto the screen. If out of bounds then there is none
                if (numSelectedCard < 9) //9 is no card
                {

                    //Update which card our selected one is
                    lblSelCardRank.Text = ConvertRankNumberToText(CardArray[numSelectedCard, 0]);
                    lblSelCardSuit.Text = ConvertSuitNumberToText(CardArray[numSelectedCard, 1]);
                }
                else
                {
                    lblSelCardRank.Text = "None";
                    lblSelCardSuit.Text = "None";
                }

                if (boolCurrentlyCalculating) lblCalcingNow.Text = "Yes";
                else lblCalcingNow.Text = "No";

                
                //TEST CODE ====================================
               // if (chkTEST.Checked) PrintAllRankCountsToOutput();//check test doesnt exist anymore
                //END OF TEST CODE  ====================================
            
                //::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::

                */

                //INTERFACE FUNCTIONALITY
                //===================================================
                //Controlling the number of opponents input
                if (chkSecondPlayer)
                {
                    pic2ndHandAccomp.Visible = true;
                    picIsAccompCheck.Visible = true;
             
                    
                    if (chkSecondAccomp)
                    {
                        //lblEnterNumOpponents.ForeColor = Color.White;
                        numNumberOpponents.Enabled = true;

                        //lblEnterNumOpponents.Text = "Number of Other Opponents";
                    }
                    else
                    {
                        //lblEnterNumOpponents.Text = "Number of Opponents";
                        //lblEnterNumOpponents.ForeColor = Color.Gray;
                       numNumberOpponents.Enabled = false;
                    }
                
                    //picOppCardOne.Visible = true;
                    //picOppCardTwo.Visible = true;
                    //lblOppHand.Visible = true;
                }
                else
                {
                    pic2ndHandAccomp.Visible = false;
                    picIsAccompCheck.Visible = false;

                    /*
                    lblEnterNumOpponents.Text = "Number of Opponents";
                    lblEnterNumOpponents.ForeColor = Color.White;
                      */
                    numNumberOpponents.Enabled = true;


                    //picOppCardOne.Visible = false;
                    //picOppCardTwo.Visible = false;
                    //lblOppHand.Visible = false;
                }


                //Controlling the continuous calculation buttom
                if(boolContCalc)
                {
                    btnContCalc.Visible = false;
                }
                else
                {
                    btnContCalc.Visible = true;
                    if (justChangedContCalc) //We have just selected or deselected cont calc
                    {
                        //Reset the calc (stops auto calcig if just checked and un checked button
                        btnContCalc.Text = "Calculate";
                        boolCalcNow = false; //ALSO DONE ON CHECKBUTTON CHANGE FOR TIDYNESS WHEN COMMING OUT OF NON-CONT CALC
                        justChangedContCalc = false;
                    }

                   // if (boolCalcNow) lblContCalc.Text = "Yes";
                   // else lblContCalc.Text = "No";
                }
                

                //Controlling the selected card
                if (boolCardSelected)
                {
                    //Run card border update software (so could be expanded later to do more fancy things
                    UpdateCardBorders();
                    boolCardSelected = false;
                }
                


      
                //WINDOWS - DO EVENTS AND CLOSING DOWN OF THE PROGRAM
                //===================================================
                //As I like to say...Let windows do its s**t!
                Application.DoEvents();

                //Check for closed form
                if (frmClosing)
                {
                    isRunning = false;
                    Application.Exit();
                }
                //===================================================

            } while (isRunning);

        }//END OF CONTROL LOOP METHOD





        //========================================================================================================================================================



        //MY METHODS======================================================


        //METHOD TO GIVE CARD (RANK AND SUIT) FROM MOUSE POSITION OVER DECK
        private void CalculateCardMouseOverOnDeck(int x, int y, int deckwidth, int deckheight, ref int Rank,ref int Suit)
        {
            //This method looks a rectangle and works out which of the 13x4 squares the mouse is in
            //by doing a relative analysis (does not account for the borders, and may need re write if 
            //have problems with this later
            double posX;
            double posY;

            posX = (double)(((1.0 *x) / (1.0 * deckwidth))* 13.0);
            posY = (double)(((1.0 *y) / (1.0 * deckheight))* 4.0);

            Rank = (int)posX;
            Suit = (int)posY;

            //Now as the ace is at the beginning add one and wrap it over
            Rank--;
            if (Rank <0) Rank = 12;

        }

        //METHOD TO UPDATE THE BORDER OF THE SELECTED CARDS
        private void UpdateCardBorders()
        {
            //Simple borders, will have to improve

            //Make all no borders
            /*
             picOppCardOne.BorderStyle = BorderStyle.None;
             picOppCardTwo.BorderStyle = BorderStyle.None;
             picPlayerCardOne.BorderStyle = BorderStyle.None;
             picPlayerCardTwo.BorderStyle = BorderStyle.None;
             picFlopCardOne.BorderStyle = BorderStyle.None;
             picFlopCardTwo.BorderStyle = BorderStyle.None;
             picFlopCardThree.BorderStyle = BorderStyle.None;
             picTurnCard.BorderStyle = BorderStyle.None;
             picRiverCard.BorderStyle = BorderStyle.None;
             */

            border1.Visible = false;
            border2.Visible = false;
            border3.Visible = false;
            border4.Visible = false;
            border5.Visible = false;
            border6.Visible = false;
            border7.Visible = false;
            border8.Visible = false;
            border9.Visible = false;

            /*
            if(numSelectedCard == 0)picOppCardOne.BorderStyle = BorderStyle.Fixed3D;
            if (numSelectedCard == 1) picOppCardTwo.BorderStyle = BorderStyle.Fixed3D;
            if (numSelectedCard == 2) picPlayerCardOne.BorderStyle = BorderStyle.Fixed3D;
            if (numSelectedCard == 3) picPlayerCardTwo.BorderStyle = BorderStyle.Fixed3D;
            if (numSelectedCard == 4) picFlopCardOne.BorderStyle = BorderStyle.Fixed3D;
            if (numSelectedCard == 5) picFlopCardTwo.BorderStyle = BorderStyle.Fixed3D;
            if (numSelectedCard == 6) picFlopCardThree.BorderStyle = BorderStyle.Fixed3D;
            if (numSelectedCard == 7) picTurnCard.BorderStyle = BorderStyle.Fixed3D;
            if (numSelectedCard == 8) picRiverCard.BorderStyle = BorderStyle.Fixed3D;
               */

            if (numSelectedCard == 0) border2.Visible = true;
            if (numSelectedCard == 1) border4.Visible = true;
            if (numSelectedCard == 2) border1.Visible = true;
            if (numSelectedCard == 3) border3.Visible = true;
            if (numSelectedCard == 4) border5.Visible = true;
            if (numSelectedCard == 5) border6.Visible = true;
            if (numSelectedCard == 6) border7.Visible = true;
            if (numSelectedCard == 7) border8.Visible = true;
            if (numSelectedCard == 8) border9.Visible = true;



            //Now make light etc

            switch (numSelectedCard)
            {
                case 0:

                    if (chkSecondPlayer)
                    {

                        MakeAllCardsDarkVersion();
                        g2 = Graphics.FromImage(bmpCard1);

                        boolCardSelected = true;
                        ShiftRank = CardArray[0, 0] + 1;

                        if (ShiftRank > 12) ShiftRank = 0;
                        if (CardArray[1, 0] != 13)
                        {
                            g2.DrawImage(bmpCardDeckLight, new Rectangle(0, 0, 34, 47), ShiftRank * 33, CardArray[0, 1] * 46, 34, 47, GraphicsUnit.Pixel);
                           
                        }
                        else g2.DrawImage(bmpCardBackLight, new Rectangle(0, 0, 34, 47), 0, 0, 34, 47, GraphicsUnit.Pixel);
                        picOppCardOne.Image = (Image)bmpCard1;

                    }
                    else
                    {
                        picOppCardOne.Image = (Image)bmpCardBackGrey;
                    }
                    break;


                case 1:

                    if (chkSecondPlayer)
                    {

                        MakeAllCardsDarkVersion();
                        g2 = Graphics.FromImage(bmpCard2);
                        boolCardSelected = true;
                        ShiftRank = CardArray[1, 0] + 1;

                        if (ShiftRank > 12) ShiftRank = 0;
                        if (CardArray[1, 0] != 13)
                        {
                            g2.DrawImage(bmpCardDeckLight, new Rectangle(0, 0, 34, 47), ShiftRank * 33, CardArray[1, 1] * 46, 34, 47, GraphicsUnit.Pixel);
                      
                        }
                        else g2.DrawImage(bmpCardBackLight, new Rectangle(0, 0, 34, 47), 0, 0, 34, 47, GraphicsUnit.Pixel);
                        picOppCardTwo.Image = (Image)bmpCard2;
                    }
                    else
                    {
                        picOppCardTwo.Image = (Image)bmpCardBackGrey;
                    }
                    break;


                case 2:


                    MakeAllCardsDarkVersion();
                    g2 = Graphics.FromImage(bmpCard3);

                    ShiftRank = CardArray[2, 0] + 1;
                    if (ShiftRank > 12) ShiftRank = 0;

                    if (CardArray[2, 0] != 13)
                    {

                        g2.DrawImage(bmpCardDeckLight, new Rectangle(0, 0, 34, 47), ShiftRank * 33, CardArray[2, 1] * 46, 34, 47, GraphicsUnit.Pixel);
                     
                    }
                    else g2.DrawImage(bmpCardBackLight, new Rectangle(0, 0, 34, 47), 0, 0, 34, 47, GraphicsUnit.Pixel);
               
                    picPlayerCardOne.Image = (Image)bmpCard3;
                    break;

                case 3:

                    MakeAllCardsDarkVersion();
                    g2 = Graphics.FromImage(bmpCard4);

                    ShiftRank = CardArray[3, 0] + 1;
                    if (ShiftRank > 12) ShiftRank = 0;

                    if (CardArray[3, 0] != 13)
                    {

                        g2.DrawImage(bmpCardDeckLight, new Rectangle(0, 0, 34, 47), ShiftRank * 33, CardArray[3, 1] * 46, 34, 47, GraphicsUnit.Pixel);
                      
                    }
                    else g2.DrawImage(bmpCardBackLight, new Rectangle(0, 0, 34, 47), 0, 0, 34, 47, GraphicsUnit.Pixel);
                    picPlayerCardTwo.Image = (Image)bmpCard4;
                    break;

                case 4:

                    MakeAllCardsDarkVersion();
                    g2 = Graphics.FromImage(bmpCard5);

                    ShiftRank = CardArray[4, 0] + 1;
                    if (ShiftRank > 12) ShiftRank = 0;

                    if (CardArray[4, 0] != 13)
                    {

                        g2.DrawImage(bmpCardDeckLight, new Rectangle(0, 0, 34, 47), ShiftRank * 33, CardArray[4, 1] * 46, 34, 47, GraphicsUnit.Pixel);
                     
                    }
                    else g2.DrawImage(bmpCardBackLight, new Rectangle(0, 0, 34, 47), 0, 0, 34, 47, GraphicsUnit.Pixel);
                    picFlopCardOne.Image = (Image)bmpCard5;
                    break;

                case 5:


                    MakeAllCardsDarkVersion();
                    g2 = Graphics.FromImage(bmpCard6);

                    ShiftRank = CardArray[5, 0] + 1;
                    if (ShiftRank > 12) ShiftRank = 0;

                    if (CardArray[5, 0] != 13)
                    {

                        g2.DrawImage(bmpCardDeckLight, new Rectangle(0, 0, 34, 47), ShiftRank * 33, CardArray[5, 1] * 46, 34, 47, GraphicsUnit.Pixel);
                       
                    }
                    else g2.DrawImage(bmpCardBackLight, new Rectangle(0, 0, 34, 47), 0, 0, 34, 47, GraphicsUnit.Pixel);
                    picFlopCardTwo.Image = (Image)bmpCard6;
                    break;

                case 6:

                    MakeAllCardsDarkVersion();
                    g2 = Graphics.FromImage(bmpCard7);

                    ShiftRank = CardArray[6, 0] + 1;
                    if (ShiftRank > 12) ShiftRank = 0;

                    if (CardArray[6, 0] != 13)
                    {

                        g2.DrawImage(bmpCardDeckLight, new Rectangle(0, 0, 34, 47), ShiftRank * 33, CardArray[6, 1] * 46, 34, 47, GraphicsUnit.Pixel);
                
                    }
                    else g2.DrawImage(bmpCardBackLight, new Rectangle(0, 0, 34, 47), 0, 0, 34, 47, GraphicsUnit.Pixel);
                    picFlopCardThree.Image = (Image)bmpCard7;
                    break;

                case 7:
                    MakeAllCardsDarkVersion();
                    g2 = Graphics.FromImage(bmpCard8);

                    ShiftRank = CardArray[7, 0] + 1;
                    if (ShiftRank > 12) ShiftRank = 0;

                    if (CardArray[7, 0] != 13)
                    {

                        g2.DrawImage(bmpCardDeckLight, new Rectangle(0, 0, 34, 47), ShiftRank * 33, CardArray[7, 1] * 46, 34, 47, GraphicsUnit.Pixel);
                       
                    }
                    else g2.DrawImage(bmpCardBackLight, new Rectangle(0, 0, 34, 47), 0, 0, 34, 47, GraphicsUnit.Pixel);
                    picTurnCard.Image = (Image)bmpCard8;
                    break;

                case 8:
                    MakeAllCardsDarkVersion();
                    g2 = Graphics.FromImage(bmpCard9);

                    ShiftRank = CardArray[8, 0] + 1;
                    if (ShiftRank > 12) ShiftRank = 0;

                    if (CardArray[8, 0] != 13)
                    {

                        g2.DrawImage(bmpCardDeckLight, new Rectangle(0, 0, 34, 47), ShiftRank * 33, CardArray[8, 1] * 46, 34, 47, GraphicsUnit.Pixel);
                      
                    }
                    else g2.DrawImage(bmpCardBackLight, new Rectangle(0, 0, 34, 47), 0, 0, 34, 47, GraphicsUnit.Pixel);
                    picRiverCard.Image = (Image)bmpCard9;
                    break;

            }

        }

        //METHOD TO CONVERT SUIT NUMBER TO TEXT
        private static string ConvertSuitNumberToText(int num)
        {
            num++; //Shirt them along one

            //1 - Spades, 2 - Hearts, 3 - Clubs, 4 - Diamonds
            string txtSuit;

            switch (num)
            {
                case 1:
                    txtSuit = "Spades";
                    break;
                case 2:
                    txtSuit = "Hearts";
                    break;
                case 3:
                    txtSuit = "Clubs";
                    break;
                case 4:
                    txtSuit = "Diamonds";
                    break;
                case 5:
                    txtSuit = "None";
                    break;
                default:
                    txtSuit = "None";
                    break;

            }
            return txtSuit;

        }

        //METHOD TO CONVERT CARD NUMBER TO TEXT
        private static string ConvertRankNumberToText(int num)
        {
            num = num+2; //Shirt them along one

            
            string txtCard;

            switch (num)
            {

                case 11:
                    txtCard = "Jack";
                    break;
                case 12:
                    txtCard = "Queen";
                    break;
                case 13:
                    txtCard = "King";
                    break;
                case 14:
                    txtCard = "Ace";
                    break;
                case 15:
                    txtCard = "None";
                    break;
                default:
                    txtCard = num.ToString();
                    break;

            }
            return txtCard;

        }

        private void CopyImageToSelectedCard(int NumCard)
        {
            //Here we cut the pic of the card we want into the selected card


            //Add and wrap with ace at bottom

            //Remeber to colour in the Card on the suit dark grey

            switch (NumCard)
            {
                case 0:
                    g = Graphics.FromImage(bmpCard1);
                    g.DrawImage(bmpCardDeckDark, new Rectangle(0, 0, 34, 47), CurrentCardRank * 33, CurrentCardSuit * 46, 34, 47, GraphicsUnit.Pixel);
                    picOppCardOne.Image = (Image)bmpCard1;

                    break;

                case 1:
                    g = Graphics.FromImage(bmpCard2);
                    g.DrawImage(bmpCardDeckDark, new Rectangle(0, 0, 34, 47), CurrentCardRank * 33, CurrentCardSuit * 46, 34, 47, GraphicsUnit.Pixel);
                    picOppCardTwo.Image = (Image)bmpCard2;
                    break;
                case 2:
                    g = Graphics.FromImage(bmpCard3);
                    g.DrawImage(bmpCardDeckDark, new Rectangle(0, 0, 34, 47), CurrentCardRank * 33, CurrentCardSuit * 46, 34, 47, GraphicsUnit.Pixel);
                    picPlayerCardOne.Image = (Image)bmpCard3;
                    break;
                case 3:
                    g = Graphics.FromImage(bmpCard4);
                    g.DrawImage(bmpCardDeckDark, new Rectangle(0, 0, 34, 47), CurrentCardRank * 33, CurrentCardSuit * 46, 34, 47, GraphicsUnit.Pixel);
                    picPlayerCardTwo.Image = (Image)bmpCard4;
                    break;
                case 4:
                    g = Graphics.FromImage(bmpCard5);
                    g.DrawImage(bmpCardDeckDark, new Rectangle(0, 0, 34, 47), CurrentCardRank * 33, CurrentCardSuit * 46, 34, 47, GraphicsUnit.Pixel);
                    picFlopCardOne.Image = (Image)bmpCard5;
                    break;
                case 5:
                    g = Graphics.FromImage(bmpCard6);
                    g.DrawImage(bmpCardDeckDark, new Rectangle(0, 0, 34, 47), CurrentCardRank * 33, CurrentCardSuit * 46, 34, 47, GraphicsUnit.Pixel);
                    picFlopCardTwo.Image = (Image)bmpCard6;
                    break;
                case 6:
                    g = Graphics.FromImage(bmpCard7);
                    g.DrawImage(bmpCardDeckDark, new Rectangle(0, 0, 34, 47), CurrentCardRank * 33, CurrentCardSuit * 46, 34, 47, GraphicsUnit.Pixel);
                    picFlopCardThree.Image = (Image)bmpCard7;
                    break;
                case 7:
                    g = Graphics.FromImage(bmpCard8);
                    g.DrawImage(bmpCardDeckDark, new Rectangle(0, 0, 34, 47), CurrentCardRank * 33, CurrentCardSuit * 46, 34, 47, GraphicsUnit.Pixel);
                    picTurnCard.Image = (Image)bmpCard8;
                    break;
                case 8:
                    g = Graphics.FromImage(bmpCard9);
                    g.DrawImage(bmpCardDeckDark, new Rectangle(0, 0, 34, 47), CurrentCardRank * 33, CurrentCardSuit * 46, 34, 47, GraphicsUnit.Pixel);
                    picRiverCard.Image = (Image)bmpCard9;
                    break;

            }

            g = Graphics.FromImage(bmpCurrentDeck);
            g.DrawImage(bmpCardDeckGrey, new Rectangle(CurrentCardRank * 33, CurrentCardSuit * 46, 34, 47),
                CurrentCardRank * 33, CurrentCardSuit * 46, 34, 47, GraphicsUnit.Pixel);
            picCardPack.Image = (Image)bmpCurrentDeck;

        }

        //SETS ALL THE BOOL ARRAY OF CARDS IN USE TO FALSE
        private void SetAllboolCardsUsedToFalse()
        {

            for (int i = 0; i < 13; i++)
            {
                for (int j = 0; j < 4; j++)
                {
                    boolCardsUsed[i, j] = false;
                    boolCardsUsedProbability[i, j] = false;
                }
            }
        }

        //UPADTES ALL THE FORM LABELS
        private void UpdateFormLabels()
        {
           
            if (boolCurrentlyCalculating)
            {
                lblIsCalculating.Text = "Yes";
            }
            else lblIsCalculating.Text = "No";


            //Update Number of Hands Played
            if (boolSetUpToGo) lblNumHandsPlayed.Text = handCount.ToString("#,##0");
            else lblNumHandsPlayed.Text = "0";

            //Update labels whilst on the fly
            //================================
            if (boolCurrentlyCalculating)
            {
                //Hands Per Second
                lblHandsPerSecond.Text = Math.Round((1.0 * handCountPerTiming / (elasped_TIME / 1000.0)), 1).ToString("#,##0");

                //Calculate the Top Hands and put the percentages into the variables
                CalculateTopHandTypes(ref topP1Hand, ref topP1Perc, ref topP2Hand, ref topP2Perc, ref topOpHand, ref topOpPerc);
              
              
                    //HAND PROBABILTIIES

                    //Player
                    //Always update these as the player is always calculated
                    lblPlayerSF.Text = Math.Round(playerOdds_Straight_Flush, numDecimalPlaces).ToString() + "%";
                    lblPlayerFK.Text = Math.Round(playerOdds_Four_Of_A_Kind, numDecimalPlaces).ToString() + "%";
                    lblPlayerFH.Text = Math.Round(playerOdds_Full_HOuse, numDecimalPlaces).ToString() + "%";
                    lblPlayerFL.Text = Math.Round(playerOdds_Flush, numDecimalPlaces).ToString() + "%";
                    lblPlayerST.Text = Math.Round(playerOdds_Straight, numDecimalPlaces).ToString() + "%";
                    lblPlayerTK.Text = Math.Round(playerOdds_Three_Of_A_Kind, numDecimalPlaces).ToString() + "%";
                    lblPlayerTP.Text = Math.Round(playerOdds_Two_Pair, numDecimalPlaces).ToString() + "%";
                    lblPlayerPR.Text = Math.Round(playerOdds_Pair, numDecimalPlaces).ToString() + "%";
                    lblPlayerHC.Text = Math.Round(playerOdds_High_Card, numDecimalPlaces).ToString() + "%";

                    if (Top_Hand_Stage != RIVER) //at the end we give exact hand
                    {
                        lblPlayerMostLikely.Text = topP1Hand + " @ " + topP1Perc.ToString("#0.00")+"%";
                    }

              

                //Opp/Accomp
                if (chkSecondPlayer)
                {
                    lblOppAccompSF.Text = Math.Round(oppaccompOdds_Straight_Flush, numDecimalPlaces).ToString() + "%";
                    lblOppAccompFK.Text = Math.Round(oppaccompOdds_Four_Of_A_Kind, numDecimalPlaces).ToString() + "%";
                    lblOppAccompFH.Text = Math.Round(oppaccompOdds_Full_HOuse, numDecimalPlaces).ToString() + "%";
                    lblOppAccompFL.Text = Math.Round(oppaccompOdds_Flush, numDecimalPlaces).ToString() + "%";
                    lblOppAccompST.Text = Math.Round(oppaccompOdds_Straight, numDecimalPlaces).ToString() + "%";
                    lblOppAccompTK.Text = Math.Round(oppaccompOdds_Three_Of_A_Kind, numDecimalPlaces).ToString() + "%";
                    lblOppAccompTP.Text = Math.Round(oppaccompOdds_Two_Pair, numDecimalPlaces).ToString() + "%";
                    lblOppAccompPR.Text = Math.Round(oppaccompOdds_Pair, numDecimalPlaces).ToString() + "%";
                    lblOppAccompHC.Text = Math.Round(oppaccompOdds_High_Card, numDecimalPlaces).ToString() + "%";

                    if (Top_Hand_Stage != RIVER) //at the end we give exact hand
                    {
                        lblSecondMostLikely.Text = topP2Hand + " @ " + topP2Perc.ToString("#0.00") + "%";
                    }
                }
                else
                {
                    lblOppAccompSF.Text = "n/a";
                    lblOppAccompFK.Text = "n/a";
                    lblOppAccompFH.Text = "n/a";
                    lblOppAccompFL.Text = "n/a";
                    lblOppAccompST.Text = "n/a";
                    lblOppAccompTK.Text = "n/a";
                    lblOppAccompTP.Text = "n/a";
                    lblOppAccompPR.Text = "n/a";
                    lblOppAccompHC.Text = "n/a";

                    lblSecondMostLikely.Text = "n/a";
                }

                //Opponent
                if ((numNumberOpponents.Enabled) && (numNumberOpponents.Value > 0))
                {
                    lblOppSF.Text = Math.Round(oppOdds_Straight_Flush, numDecimalPlaces).ToString() + "%";
                    lblOppFK.Text = Math.Round(oppOdds_Four_Of_A_Kind, numDecimalPlaces).ToString() + "%";
                    lblOppFH.Text = Math.Round(oppOdds_Full_HOuse, numDecimalPlaces).ToString() + "%";
                    lblOppFL.Text = Math.Round(oppOdds_Flush, numDecimalPlaces).ToString() + "%";
                    lblOppST.Text = Math.Round(oppOdds_Straight, numDecimalPlaces).ToString() + "%";
                    lblOppTK.Text = Math.Round(oppOdds_Three_Of_A_Kind, numDecimalPlaces).ToString() + "%";
                    lblOppTP.Text = Math.Round(oppOdds_Two_Pair, numDecimalPlaces).ToString() + "%";
                    lblOppPR.Text = Math.Round(oppOdds_Pair, numDecimalPlaces).ToString() + "%";
                    lblOppHC.Text = Math.Round(oppOdds_High_Card, numDecimalPlaces).ToString() + "%";

                    if (Top_Hand_Stage != RIVER) //at the end we give exact hand
                    {
                        lblOppMostLikely.Text = topOpHand + " @ " + topOpPerc.ToString("#0.00") + "%";
                    }
                }
                else
                {
                    lblOppSF.Text = "n/a";
                    lblOppFK.Text = "n/a";
                    lblOppFH.Text = "n/a";
                    lblOppFL.Text = "n/a";
                    lblOppST.Text = "n/a";
                    lblOppTK.Text = "n/a";
                    lblOppTP.Text = "n/a";
                    lblOppPR.Text = "n/a";
                    lblOppHC.Text = "n/a";

                    lblOppMostLikely.Text = "n/a";
                }


               //UPDATE THE WIN TEXT BOXES

                //Player
                if ((Poker_Game_Setup_State != ACCOMPLICE))
                {
                    if (Poker_Game_Setup_State == LOAN)
                    //If no Other people then draw N/A
                  
                    {
                        lblPlayerWin.Text = "n/a";
                        lblPlayerDraw.Text = "n/a";
                        lblPlayerLose.Text = "n/a";
                    }
                    else //Draw em in
                    {
                        tempDouble = Math.Round(((100.0 * (PlayerResults[0])) / handCount), 3);
                        if (tempDouble != 100.0) lblPlayerWin.Text = tempDouble.ToString("#0.00") + "%";
                        else lblPlayerWin.Text = "100%";

                        tempDouble = Math.Round(((100.0 * (PlayerResults[1])) / handCount), 3);
                        if (tempDouble != 100.0) lblPlayerDraw.Text = tempDouble.ToString("#0.00") + "%";
                        else lblPlayerDraw.Text = "100%";

                        tempDouble = Math.Round(((100.0 * (PlayerResults[2])) / handCount), 3);
                        if (tempDouble != 100.0) lblPlayerLose.Text = tempDouble.ToString("#0.00") + "%";
                        else lblPlayerLose.Text = "100%";

                    }
                }
                else
                { //So if accomplioce then consider the draw/win

                    tempDouble = Math.Round(((100.0 * (PlayerResults[0] + PlayerResults[3])) / handCount), 3);
                    if (tempDouble != 100.0) lblPlayerWin.Text = tempDouble.ToString("#0.00") + "%";
                    else lblPlayerWin.Text = "100%";

                    tempDouble = Math.Round(((100.0 * (PlayerResults[1])) / handCount), 3);
                    if (tempDouble != 100.0) lblPlayerDraw.Text = tempDouble.ToString("#0.00") + "%";
                    else lblPlayerDraw.Text = "100%";

                    tempDouble =Math.Round(((100.0 * (PlayerResults[2])) / handCount), 3);
                    if (tempDouble != 100.0) lblPlayerLose.Text = tempDouble.ToString("#0.00") + "%";
                    else lblPlayerLose.Text = "100%";
                  
                }


                //TEAM
                if ((chkSecondPlayer)&& (chkSecondAccomp))
                {
                    //Team win counts

                     tempDouble = Math.Round(((100.0 * (PlayerResults[0] + PlayerResults[3] + OppAccompResults[0])) / handCount), 3);
                    if (tempDouble != 100.0) lblTeamWin.Text = tempDouble.ToString("#0.00") + "%";
                    else lblTeamWin.Text = "100%";

                    tempDouble = Math.Round(((100.0 * (PlayerResults[1] + OppAccompResults[1])) / handCount), 3);
                    if (tempDouble != 100.0) lblTeamDraw.Text = tempDouble.ToString("#0.00") + "%";
                    else lblTeamDraw.Text = "100%";

                    tempDouble = Math.Round(((100.0 * (handCount - OppResults[2] - ((PlayerResults[1] + OppAccompResults[1])))) / handCount), 3);
                    if (tempDouble != 100.0) lblTeamLose.Text = tempDouble.ToString("#0.00") + "%";
                    else lblTeamLose.Text = "100%";

                  
                }
                else
                {
                    lblTeamWin.Text = "n/a";
                    lblTeamDraw.Text = "n/a";
                    lblTeamLose.Text = "n/a";
                }


                //ACCOMPS
                if (chkSecondPlayer)
                {

                    if ((Poker_Game_Setup_State != ACCOMPLICE)) //MAKES A DIFFERENCE IF YOU CONSIDER DRAW/WINS (state 4)
                    {

                        tempDouble = Math.Round(((100.0 * (OppAccompResults[0])) / handCount), 3);
                        if (tempDouble != 100.0) lblOppWin.Text = tempDouble.ToString("#0.00") + "%";
                        else lblOppWin.Text = "100%";

                        tempDouble = Math.Round(((100.0 * (OppAccompResults[1])) / handCount), 3);
                        if (tempDouble != 100.0) lblOppDraw.Text = tempDouble.ToString("#0.00") + "%";
                        else lblOppDraw.Text = "100%";

                        tempDouble = Math.Round(((100.0 * (OppAccompResults[2])) / handCount), 3);
                        if (tempDouble != 100.0) lblOppLose.Text = tempDouble.ToString("#0.00") + "%";
                        else lblOppLose.Text = "100%";

                      
                    }
                    else
                    {
                        tempDouble = Math.Round(((100.0 * (OppAccompResults[0] + OppAccompResults[3])) / handCount), 3);
                        if (tempDouble != 100.0) lblOppWin.Text = tempDouble.ToString("#0.00") + "%";
                        else lblOppWin.Text = "100%";

                        tempDouble = Math.Round(((100.0 * (OppAccompResults[1])) / handCount), 3);
                        if (tempDouble != 100.0) lblOppDraw.Text = tempDouble.ToString("#0.00") + "%";
                        else lblOppDraw.Text = "100%";

                        tempDouble = Math.Round(((100.0 * (OppAccompResults[2])) / handCount), 3);
                        if (tempDouble != 100.0) lblOppLose.Text = tempDouble.ToString("#0.00") + "%";
                        else lblOppLose.Text = "100%";

                    }
                }

                else
                {
                    lblOppWin.Text = "n/a";
                    lblOppDraw.Text = "n/a";
                    lblOppLose.Text = "n/a";
                }


                if (Top_Hand_Stage == RIVER)
                {
                    //NOW LOOK AT THE MOST LIKELY HAND S**T (RECYCLING VARIABLES TEMPINT AND TEMPRANK)
                    tempInt = 0; //Gonna use this for counting
                    tempInt2 = 0;
                    tempInt3 = 0;

                    tempORank = 0;
                    tempPRank = 0;
                    tempRank = 0;

                    for (int k = 0; k < 7263; k++)
                    {
                        //Go through and find the most likely rank
                        if (PlayerHandCounts[k] > tempInt) //If there is higher count in [k] then make the hiest count found tempINT and store rank as k
                        {
                            tempInt = PlayerHandCounts[k];
                            tempPRank = k;
                        }

                        //On last one
                        if (k == 7262)
                        {
                            tempDouble = 100.0 * (1.0 * tempInt) / (1.0 * handCount);
                            lblPlayerMostLikely.Text = Namer.SimpleHandNamer(tempPRank).Trim() + " @ " + tempDouble.ToString("#0.00") + "%";

                        }

                        if (chkSecondPlayer) //If have another player cards
                        {
                            if (OppAccompHandCounts[k] > tempInt2) //If there is higher count in [k] then make the hiest count found tempINT and store rank as k
                            {
                                tempInt2 = OppAccompHandCounts[k];
                                tempORank = k;
                            }

                            if (k == 7262)
                            {
                                tempDouble = 100.0 * (1.0 * tempInt2) / (1.0 * handCount);
                                lblSecondMostLikely.Text = Namer.SimpleHandNamer(tempORank).Trim() + " @ " + tempDouble.ToString("#0.00") + "%";

                            }

                        }
                        else
                        {
                            if (k == 7262) lblSecondMostLikely.Text = "n/a";
                        }

                        
                        

                        if ((numNumberOpponents.Value > 0) && (chkSecondAccomp)) //If have any numbered opponents
                        {
                            //Not going to use the unique method for those with cards left as gives misleading results.
                            /*
                            if (OppHandCounts[k] > tempInt3) //If there is higher count in [k] then make the hiest count found tempINT and store rank as k
                            {
                                tempInt3 = OppHandCounts[k];
                                tempRank = k;
                            }
                             */

                            if (k == 7262)
                            {
                                lblOppMostLikely.Text = topOpHand + " @ " + topOpPerc.ToString("#0.00") + "%";

                                /*
                                tempDouble = 100.0 * (1.0 * tempInt3) / (1.0 * handCount);
                                lblOppMostLikely.Text = Namer.SimpleHandNamer(tempRank).Trim() + " @ " + tempDouble.ToString("#0.00") + "%";
                                 * */

                            }
                        }
                        else if (k == 7262) lblOppMostLikely.Text = "n/a";
                       
                    }
                }
            }
            else
            {
                lblHandsPerSecond.Text = "n/a";

            }
            //================================
            //END OF IF WE ARE CALCULATING IF STIPULATION THINGY
        }

        private void MakeWinLoseDrawBoxesShow()
        {
            switch (Poker_Game_Setup_State)
            {
                case LOAN:
                    PICtEAM.Visible = false;
                    PICtEAMWLD.Visible = false;
                    lblTeamWin.Visible = false;
                    lblTeamLose.Visible = false;
                    lblTeamDraw.Visible = false;

                    pic2nd.Visible = false;
                    pic2ndwld.Visible = false;
                    lblOppWin.Visible = false;
                    lblOppDraw.Visible = false;
                    lblOppLose.Visible = false;

                    picplayer.Visible = false;
                    picPlayerwld.Visible = false;
                    lblPlayerWin.Visible = false;
                    lblPlayerDraw.Visible = false;
                    lblPlayerLose.Visible = false;

                    break;

                case SINGLE:
                    PICtEAM.Visible = false;
                    PICtEAMWLD.Visible = false;
                    lblTeamWin.Visible = false;
                    lblTeamLose.Visible = false;
                    lblTeamDraw.Visible = false;

                    pic2nd.Visible = false;
                    pic2ndwld.Visible = false;
                    lblOppWin.Visible = false;
                    lblOppDraw.Visible = false;
                    lblOppLose.Visible = false;

                    picplayer.Visible = true;
                    picPlayerwld.Visible = true;
                    lblPlayerWin.Visible = true;
                    lblPlayerDraw.Visible = true;
                    lblPlayerLose.Visible = true;
                    break;

                case HEADSUP:
                    PICtEAM.Visible = false;
                    PICtEAMWLD.Visible = false;
                    lblTeamWin.Visible = false;
                    lblTeamLose.Visible = false;
                    lblTeamDraw.Visible = false;

                    pic2nd.Visible = true;
                    pic2ndwld.Visible = true;
                    lblOppWin.Visible = true;
                    lblOppDraw.Visible = true;
                    lblOppLose.Visible = true;

                    picplayer.Visible = true;
                    picPlayerwld.Visible = true;
                    lblPlayerWin.Visible = true;
                    lblPlayerDraw.Visible = true;
                    lblPlayerLose.Visible = true;
                    break;

                case ACCOMPLICE:
                    PICtEAM.Visible = true;
                    PICtEAMWLD.Visible = true;
                    lblTeamWin.Visible = true;
                    lblTeamLose.Visible = true;
                    lblTeamDraw.Visible = true;

                    pic2nd.Visible = true;
                    pic2ndwld.Visible = true;
                    lblOppWin.Visible = true;
                    lblOppDraw.Visible = true;
                    lblOppLose.Visible = true;

                    picplayer.Visible = true;
                    picPlayerwld.Visible = true;
                    lblPlayerWin.Visible = true;
                    lblPlayerDraw.Visible = true;
                    lblPlayerLose.Visible = true;
                    break;

            }


        }

        //METHOD TO CONVERT STATE NUMBER TO TEXT FOR TESTING
        private static string ConvertGameStateToString(int state)
        {

            string txtState;

            switch (state)
            {

                case 1:
                    txtState = "NO OPPONENT";
                    break;
                case 2:
                    txtState = "SINGLE PLAYER";
                    break;
                case 3:
                    txtState = "HEADSUP";
                    break;
                case 4:
                    txtState = "ACCOMPLICE";
                    break;
                default :
                    txtState = "out of bounds state";
                    break;
            }
            return txtState;
        }

        //METHOD TO CONVERT HAND STAGE NUMBER TO TEXT FOR TESTING
        private static string ConvertHandStageToString(int stage)
        {

            string txtState;

            switch (stage)
            {

                case 0:
                    txtState = "NO CARDS";
                    break;
                case 1:
                    txtState = "TWO CARDS";
                    break;
                case 2:
                    txtState = "FLOP";
                    break;
                case 3:
                    txtState = "TURN";
                    break;
                case 4:
                    txtState = "RIVER";
                    break;
                default:
                    txtState = "out of bounds stage";
                    break;
            }
            return txtState;
        }

        //CALCULATE THE GAME STATE
        private void CalculateGameState()
        {
            //This Code calculates a int corresponding to the game state set up by the user
            if (chkSecondPlayer)
            {
                //ALl those which involve another players cards
                if (chkSecondAccomp)
                {
                    //Ensure we make number of players greater than 0
                    if (numNumberOpponents.Value < 1) numNumberOpponents.Value = 1;
                    Poker_Game_Setup_State = ACCOMPLICE;
                }
                else
                {
                    Poker_Game_Setup_State = HEADSUP;
                }
            }
            else
            {

                //All those that involve just one set of cards
                if (numNumberOpponents.Value == 0)
                {
                    //Loan Player
                    Poker_Game_Setup_State = LOAN;
                }
                else
                {
                    //Single Player
                    Poker_Game_Setup_State = SINGLE;
                }
            }
           
        }

        //CALCULATE THE GAME STATE
        private void CalculateTopStageAndCompleteness()
        {
           //This Code sets up 
           //public bool[] Poker_Hand_Stage_Complete;
           //public int Top_Hand_Stage;
           //public bool boolSetUpToGo = false;

            //Reset all variables
            for (int i = 0; i < 5; i++)
            {
                Poker_Hand_Stage_Complete[i] = false;
                Poker_Hand_Stage_Used[i] = false;
            }

            //Check for each stage to see if being used

            //NONE - No Cards (Just gonna check rank to see if card being used)
            tempBool = false;
            tempInt = 0;
            if (chkSecondPlayer)
            {
                for (int i = 0; i < 4; i++) { if (CardArray[i, 0] != 13) { tempBool = true; tempInt++; } }
                if (tempInt == 4) Poker_Hand_Stage_Complete[HANDS] = true;
            }
            else
            {
                tempInt = 0;
                for (int i = 2; i < 4; i++) { if (CardArray[i, 0] != 13) { tempBool = true; tempInt++; } }
                if (tempInt == 2) Poker_Hand_Stage_Complete[HANDS] = true;
            }
            //Set Up NONE being used
            if (tempBool)
            {
                Poker_Hand_Stage_Used[HANDS] = true;
                Poker_Hand_Stage_Used[NONE] = true;
                Poker_Hand_Stage_Complete[NONE] = true; //Its always true!
            }
            else
            {
                Poker_Hand_Stage_Used[NONE] = true;
                Poker_Hand_Stage_Complete[NONE] =true; //Its always true!
            }
            
            //FLOP - (Just gonna check rank to see if card being used)
            tempBool = false;
            tempInt = 0;
            for (int i = 4; i < 7; i++) { if (CardArray[i, 0] != 13) { tempBool = true; tempInt++; } }
            if (tempBool) Poker_Hand_Stage_Used[FLOP] = true;
            if (tempInt == 3) Poker_Hand_Stage_Complete[FLOP] = true;

            //TURN - (Just gonna check rank to see if card being used)
            if (CardArray[7, 0] != 13) { Poker_Hand_Stage_Used[TURN] = true; Poker_Hand_Stage_Complete[TURN] = true; }
            //RIVER - (Just gonna check rank to see if card being used)
            if (CardArray[8, 0] != 13) {Poker_Hand_Stage_Used[RIVER] = true;Poker_Hand_Stage_Complete[RIVER] = true; }

            

            //Count downwards and find the highest stage, set as top stage, then see if all are complete below and including to 
            //ready to go message.
            
            //FIND TOP HAND STAGE
            for (int i = 4; i > -1; i--)
            {
                if (Poker_Hand_Stage_Used[i] == true)
                {
                    Top_Hand_Stage = i;
                    break;
                }
            }

            tempBool = true; //ie we are ready to go, the following checks may change this
            //NOW CHECK AND ENSURE IF STAGE IS COMPLETE
            for (int i = Top_Hand_Stage; i > -1; i--)
            {
                if (Poker_Hand_Stage_Complete[i] == false)
                {
                    tempBool = false;
                    break;
                }
            }

            //Are we set up and ready to go?
            if (tempBool) boolSetUpToGo = true;
            else boolSetUpToGo = false;

            //DEBUG
            /*System.Diagnostics.Debug.WriteLine("Complete?\nNONE - " + Poker_Hand_Stage_Complete[NONE].ToString() + "\nHANDS - "
                + Poker_Hand_Stage_Complete[HANDS].ToString() + "\nFLOP - " + Poker_Hand_Stage_Complete[FLOP].ToString()
                + "\nTURN - " + Poker_Hand_Stage_Complete[TURN].ToString() + "\nRIVER - " + Poker_Hand_Stage_Complete[RIVER].ToString());
            */
        }

        //=======================================================================================================================================
        //RUN EVERYFRAME TO CONTINUE A CALCULATION
        public void RunStepCalculation()
        {
            //THIS METHOD BELOW IS THE ONE THAT WILL PROBABLY REQUIRE THE MOST OPTIMIZING

            //This may be the long way of doing it, but i want to make the process through the code as fast as possible
            
            //So now we get a chance to work out some hands, so we simply play the number we are allowed to play
            
            handCountPerTiming = 0; //reset count

            Timer.Reset();
            Timer.Start();
            do
            {
                if (handCount < MAXINTEGERSIZE)
                { //Over whole subroutine

                    handCount++;
                    handCountPerTiming++;



                    //Generate own hand
                    switch (Top_Hand_Stage)
                    {
                        //NO CARDS ARE OUT YET
                        case NONE:
                            CardToStartFrom = 0;
                            break;
                        //THE HANDS HAVE BEEN DRAWN
                        case HANDS:
                            CardToStartFrom = 2;
                            break;

                        //THE FLOP IS ON THE TABLE
                        case FLOP:
                            CardToStartFrom = 5;
                            break;

                        //THE TURN IS OUT
                        case TURN:
                            CardToStartFrom = 6;
                            break;

                        //THE RIVER IS OUT
                        case RIVER:
                            CardToStartFrom = 7;//DOESNT EXIST IN ARRAY SO CHECK AS YOU HAVE YOUR HAND IN THIS CASE!!
                            break;
                    }


                    switch (Poker_Game_Setup_State)
                    {
                        case LOAN:
                            //System.Diagnostics.Debug.WriteLine("LOAN");
                            //=====================================================================================================
                            //There is no winning or losing here, just make a random hand and gets its rank
                            //ASSIGN CARDS
                            for (int i = 0; i < 7; i++) //ONE FOR EACH CARD
                            {

                                if (i < CardToStartFrom) //Note i is 7 (RIVER) then all will be done here!
                                {
                                    //Here we just use the cards already set (The Card value has already been pushed on 2 when Odds Setup MEthod was run
                                    boolCardsUsedProbability[Player7Cards[i, 0] - 2, Player7Cards[i, 1]] = true; //Ensure will not be used again
                                }

                                else
                                {

                                    tempBool = false;
                                    do
                                    {
                                        tempInt = RND.Next(0, 13);
                                        tempInt2 = RND.Next(0, 4); //Generates 0 to 3
                                        //Check make sure not being used, if its not then let us pass!
                                        if (boolCardsUsedProbability[tempInt, tempInt2] == false) tempBool = true;
                                    } while (!tempBool);
                                    //Assign Cards
                                    Player7Cards[i, 0] = tempInt + 2;//Generates 0 to 12 (+2 as hand calc takes 2 to 14)
                                    Player7Cards[i, 1] = tempInt2;
                                    //Ensure that these cards are now used
                                    boolCardsUsedProbability[tempInt, tempInt2] = true;
                                    //System.Diagnostics.Debug.WriteLine("Random Card : " + tempInt.ToString() + "," + tempInt2.ToString());
                                }

                            }
                            //DEAL WITH SUMS AND COUNTS AND RANKS
                            //Calculate the Rank
                            tempPRank = Ranker.CalculateHandRank(ref Ranker.NonSuitedHandRanks, ref Ranker.FlushHandRanks,
                                ref Ranker.primes, ref Player7Cards, ref HandOfFiveCards);
                            //Add to the Rankings
                            PlayerHandCounts[tempPRank] = PlayerHandCounts[tempPRank] + 1;
                            //System.Diagnostics.Debug.WriteLine("number now in that rank space " + tempPRank.ToString()+ " : "+PlayerHandCounts[tempPRank].ToString());
                            //Now remove the cards from being used
                            for (int i = 0; i < 7; i++) boolCardsUsedProbability[Player7Cards[i, 0] - 2, Player7Cards[i, 1]] = false;//- 2 to knock it back to 0 to 12
                            break;
                        //=====================================================================================================
                        case SINGLE:
                            //System.Diagnostics.Debug.WriteLine("SINGLE");
                            //=====================================================================================================
                            //Player versus a number of uknown opponents
                            //ASSIGN CARDS
                            for (int i = 0; i < 7; i++) //ONE FOR EACH CARD
                            {
                                if (i < CardToStartFrom) //Note i is 7 (RIVER) then all will be done here!
                                {
                                    //Here we just use the cards already set (The Card value has already been pushed on 2 when Odds Setup MEthod was run
                                    boolCardsUsedProbability[Player7Cards[i, 0] - 2, Player7Cards[i, 1]] = true; //Ensure will not be used again
                                }
                                else
                                {
                                    tempBool = false;
                                    do
                                    {
                                        tempInt = RND.Next(0, 13);
                                        tempInt2 = RND.Next(0, 4);
                                        //Check make sure not being used, if its not then let us pass!
                                        if (!boolCardsUsedProbability[tempInt, tempInt2]) tempBool = true;
                                    } while (!tempBool);
                                    //Assign Cards
                                    Player7Cards[i, 0] = tempInt + 2;//Generates 0 to 12 (+2 as hand calc takes 2 to 14);
                                    Player7Cards[i, 1] = tempInt2;
                                    //Ensure that these cards are now used
                                    boolCardsUsedProbability[tempInt, tempInt2] = true;
                                }
                            }
                            //Calculate the Rank
                            tempPRank = Ranker.CalculateHandRank(ref Ranker.NonSuitedHandRanks, ref Ranker.FlushHandRanks,
                                ref Ranker.primes, ref Player7Cards, ref HandOfFiveCards);
                            //Add to the Rankings
                            PlayerHandCounts[tempPRank]++;


                            //Reset Top Found Rank
                            highRank = 10000;
                            //Rest Count to ensure can reset all the cards out
                            countOppCardsOut = 0;

                            //Now do the hands for each opponenet
                            for (int j = 0; j < numNumberOpponents.Value; j++)
                            {
                                for (int i = 0; i < 7; i++) //ONE FOR EACH CARD
                                {
                                    //For the first 5 carsd must use players last 5
                                    if (i < 5)
                                    {
                                        Opp7Cards[i, 0] = Player7Cards[i + 2, 0];
                                        Opp7Cards[i, 1] = Player7Cards[i + 2, 1];
                                    }
                                    else
                                    {
                                        //Need to make random Cards

                                        tempBool = false;
                                        do
                                        {
                                            tempInt = RND.Next(0, 13);
                                            tempInt2 = RND.Next(0, 4);
                                            //Check make sure not being used, if its not then let us pass!
                                            if (!boolCardsUsedProbability[tempInt, tempInt2]) tempBool = true;
                                        } while (!tempBool);
                                        //Assign Cards
                                        Opp7Cards[i, 0] = tempInt + 2;//Generates 0 to 12 (+2 as hand calc takes 2 to 14);
                                        Opp7Cards[i, 1] = tempInt2;
                                        //Ensure that these cards are now used
                                        boolCardsUsedProbability[tempInt, tempInt2] = true;

                                        //Store its location
                                        AllOppCards[countOppCardsOut, 0] = tempInt + 2;
                                        AllOppCards[countOppCardsOut, 1] = tempInt2;
                                        //Another card is out
                                        countOppCardsOut++;
                                    }

                                }

                                tempRank = Ranker.CalculateHandRank(ref Ranker.NonSuitedHandRanks, ref Ranker.FlushHandRanks,
                                ref Ranker.primes, ref Opp7Cards, ref HandOfFiveCards);

                                OppHandCounts[tempRank]++;
                                if (tempRank < highRank) highRank = tempRank; //Replace if a better hand

                            }

                            //So Who Won??

                            //Now see who won (LOWER RANK IS BETTER)
                            if (tempPRank <= highRank)
                            {
                                if (tempPRank != highRank) { PlayerResults[0]++; OppResults[2]++; } //WIN
                                else { PlayerResults[1]++; OppResults[1]++; } //DRAW
                            }
                            else { PlayerResults[2]++; OppResults[0]++; } //LOSE

                            //Now remove the cards from being used
                            for (int i = 0; i < 7; i++) boolCardsUsedProbability[Player7Cards[i, 0] - 2, Player7Cards[i, 1]] = false;
                            //Remove the scummy opponenets cards
                            for (int j = 0; j < countOppCardsOut; j++) boolCardsUsedProbability[AllOppCards[j, 0] - 2, AllOppCards[j, 1]] = false;

                            break;
                        //=====================================================================================================
                        case HEADSUP:
                            //System.Diagnostics.Debug.WriteLine("HEADSUP");
                            //=====================================================================================================
                            //We have to make two hands and then compare them.
                            //ASSIGN CARDS
                            for (int i = 0; i < 7; i++) //ONE FOR EACH CARD
                            {
                                if (i < CardToStartFrom) //Note i is 7 (RIVER) then all will be done here!
                                {
                                    //Here we just use the cards already set (The Card value has already been pushed on 2 when Odds Setup MEthod was run
                                    boolCardsUsedProbability[Player7Cards[i, 0] - 2, Player7Cards[i, 1]] = true; //Ensure will not be used again
                                }
                                else
                                {
                                    tempBool = false;
                                    //Player Hands
                                    do
                                    {
                                        tempInt = RND.Next(0, 13);
                                        tempInt2 = RND.Next(0, 4);
                                        //Check make sure not being used, if its not then let us pass!
                                        if (!boolCardsUsedProbability[tempInt, tempInt2]) tempBool = true;
                                    } while (!tempBool);
                                    //Assign Cards
                                    Player7Cards[i, 0] = tempInt + 2;//Generates 0 to 12 (+2 as hand calc takes 2 to 14);
                                    Player7Cards[i, 1] = tempInt2;
                                    //Ensure that these cards are now used
                                    boolCardsUsedProbability[tempInt, tempInt2] = true;

                                }


                                //Now if we are starting at 0, then I need to randomise the first two cards!
                                if (CardToStartFrom < 2) //I.e. Zero!
                                {
                                    if (i < 2) //Ensure we are on the first two cards!
                                    {
                                        tempBool = false;
                                        do
                                        {
                                            tempInt = RND.Next(0, 13);
                                            tempInt2 = RND.Next(0, 4);
                                            //Check make sure not being used, if its not then let us pass!
                                            if (!boolCardsUsedProbability[tempInt, tempInt2]) tempBool = true;
                                        } while (!tempBool);
                                        //Assign Cards
                                        OppAccomp7Cards[i, 0] = tempInt + 2;
                                        OppAccomp7Cards[i, 1] = tempInt2;
                                        //Ensure that these cards are now used
                                        boolCardsUsedProbability[tempInt, tempInt2] = true;
                                    }
                                }
                                else
                                {
                                    //IF THE CARD TO START FROM IS HIGHER< REMEMBER WE JUST USE THE CARDS THAT WERE LOADED IN ODDS SET UP
                                    //BUT WE MUST MAKE SURE THIS CANNOT BE USED AGAIN!!

                                    if (i < CardToStartFrom) //Note i is 7 (RIVER) then all will be done here!
                                    {
                                        //Here we just use the cards already set (The Card value has already been pushed on 2 when Odds Setup MEthod was run
                                        boolCardsUsedProbability[OppAccomp7Cards[i, 0] - 2, OppAccomp7Cards[i, 1]] = true; //Ensure will not be used again

                                    }
                                }



                                //Opponent Hands
                                //For his final 5 use players final 5
                                if (i > 1)
                                {
                                    //Use players 
                                    OppAccomp7Cards[i, 0] = Player7Cards[i, 0];
                                    OppAccomp7Cards[i, 1] = Player7Cards[i, 1];
                                }
                                else
                                {
                                    //Nothign as they are pre set
                                }

                            }


                            //DEAL WITH SUMS AND COUNTS AND RANKS


                            //Calculate the Rank of Player
                            tempPRank = Ranker.CalculateHandRank(ref Ranker.NonSuitedHandRanks, ref Ranker.FlushHandRanks,
                                ref Ranker.primes, ref Player7Cards, ref HandOfFiveCards);
                            //Calculate the Rank of Opponent
                            tempORank = Ranker.CalculateHandRank(ref Ranker.NonSuitedHandRanks, ref Ranker.FlushHandRanks,
                               ref Ranker.primes, ref OppAccomp7Cards, ref HandOfFiveCards);

                            //Add to the Rankings
                            PlayerHandCounts[tempPRank]++;
                            OppAccompHandCounts[tempORank]++;

                            //Now see who won (LOWER RANK IS BETTER)
                            if (tempPRank <= tempORank)
                            {
                                if (tempPRank != tempORank) { PlayerResults[0]++; OppAccompResults[2]++; } //WIN
                                else { PlayerResults[1]++; OppAccompResults[1]++; } //DRAW
                            }
                            else { PlayerResults[2]++; OppAccompResults[0]++; } //LOSE

                            //Now remove the cards from being used
                            for (int i = 0; i < 7; i++)
                            {
                                boolCardsUsedProbability[Player7Cards[i, 0] - 2, Player7Cards[i, 1]] = false;
                                boolCardsUsedProbability[OppAccomp7Cards[i, 0] - 2, OppAccomp7Cards[i, 1]] = false;
                            }
                            break;
                        //=====================================================================================================
                        case ACCOMPLICE:
                            //System.Diagnostics.Debug.WriteLine("ACCOMPICE");
                            //=====================================================================================================
                            //Player versus a number of uknown opponents
                            //ASSIGN CARDS
                            for (int i = 0; i < 7; i++) //ONE FOR EACH CARD
                            {
                                if (i < CardToStartFrom) //Note i is 7 (RIVER) then all will be done here!
                                {
                                    //Here we just use the cards already set (The Card value has already been pushed on 2 when Odds Setup MEthod was run
                                    boolCardsUsedProbability[Player7Cards[i, 0] - 2, Player7Cards[i, 1]] = true; //Ensure will not be used again
                                }
                                else
                                {
                                    //Player Hands
                                    tempBool = false;
                                    do
                                    {
                                        tempInt = RND.Next(0, 13);
                                        tempInt2 = RND.Next(0, 4);
                                        //Check make sure not being used, if its not then let us pass!
                                        if (!boolCardsUsedProbability[tempInt, tempInt2]) tempBool = true;
                                    } while (!tempBool);
                                    //Assign Cards
                                    Player7Cards[i, 0] = tempInt + 2;
                                    Player7Cards[i, 1] = tempInt2;
                                    //Ensure that these cards are now used
                                    boolCardsUsedProbability[tempInt, tempInt2] = true;
                                }


                                //Now if we are starting at 0, then I need to randomise the first two cards!
                                if (CardToStartFrom < 2) //I.e. Zero!
                                {
                                    if (i < 2) //Ensure we are on the first two cards!
                                    {
                                        tempBool = false;
                                        do
                                        {
                                            tempInt = RND.Next(0, 13);
                                            tempInt2 = RND.Next(0, 4);
                                            //Check make sure not being used, if its not then let us pass!
                                            if (!boolCardsUsedProbability[tempInt, tempInt2]) tempBool = true;
                                        } while (!tempBool);
                                        //Assign Cards
                                        OppAccomp7Cards[i, 0] = tempInt + 2;
                                        OppAccomp7Cards[i, 1] = tempInt2;
                                        //Ensure that these cards are now used
                                        boolCardsUsedProbability[tempInt, tempInt2] = true;
                                    }
                                }
                                else
                                {
                                    //IF THE CARD TO START FROM IS HIGHER< REMEMBER WE JUST USE THE CARDS THAT WERE LOADED IN ODDS SET UP
                                    //BUT WE MUST MAKE SURE THIS CANNOT BE USED AGAIN!!

                                    if (i < CardToStartFrom) //Note i is 7 (RIVER) then all will be done here!
                                    {
                                        //Here we just use the cards already set (The Card value has already been pushed on 2 when Odds Setup MEthod was run
                                        boolCardsUsedProbability[OppAccomp7Cards[i, 0] - 2, OppAccomp7Cards[i, 1]] = true; //Ensure will not be used again

                                    }
                                }


                                //Opponent Hands
                                //For his final 5 use players final 5
                                if (i > 1)
                                {
                                    //Use players 
                                    OppAccomp7Cards[i, 0] = Player7Cards[i, 0];
                                    OppAccomp7Cards[i, 1] = Player7Cards[i, 1];
                                }
                                else
                                {
                                    //Nothign as they are pre set
                                }
                            }
                            //Calculate the Rank of Player
                            tempPRank = Ranker.CalculateHandRank(ref Ranker.NonSuitedHandRanks, ref Ranker.FlushHandRanks,
                                ref Ranker.primes, ref Player7Cards, ref HandOfFiveCards);
                            //Calculate the Rank of Opponent
                            tempORank = Ranker.CalculateHandRank(ref Ranker.NonSuitedHandRanks, ref Ranker.FlushHandRanks,
                               ref Ranker.primes, ref OppAccomp7Cards, ref HandOfFiveCards);

                            //Add to the Rankings
                            PlayerHandCounts[tempPRank]++;
                            OppAccompHandCounts[tempORank]++;


                            //Reset Top Found Rank
                            highRank = 10000;
                            //Rest Count to ensure can reset all the cards out
                            countOppCardsOut = 0;

                            for (int j = 0; j < numNumberOpponents.Value; j++)
                            {
                                for (int i = 0; i < 7; i++) //ONE FOR EACH CARD
                                {
                                    //For the first 5 carsd must use players last 5
                                    if (i < 5)
                                    {
                                        Opp7Cards[i, 0] = Player7Cards[i + 2, 0];
                                        Opp7Cards[i, 1] = Player7Cards[i + 2, 1];
                                    }
                                    else
                                    {
                                        //Need to make random Cards

                                        tempBool = false;
                                        do
                                        {
                                            tempInt = RND.Next(0, 13);
                                            tempInt2 = RND.Next(0, 4);
                                            //Check make sure not being used, if its not then let us pass!
                                            if (!boolCardsUsedProbability[tempInt, tempInt2]) tempBool = true;
                                        } while (!tempBool);
                                        //Assign Cards
                                        Opp7Cards[i, 0] = tempInt + 2;//Generates 0 to 12 (+2 as hand calc takes 2 to 14);
                                        Opp7Cards[i, 1] = tempInt2;
                                        //Ensure that these cards are now used
                                        boolCardsUsedProbability[tempInt, tempInt2] = true;

                                        //Store its location
                                        AllOppCards[countOppCardsOut, 0] = tempInt + 2;
                                        AllOppCards[countOppCardsOut, 1] = tempInt2;
                                        //Another card is out
                                        countOppCardsOut++;
                                    }

                                }

                                tempRank = Ranker.CalculateHandRank(ref Ranker.NonSuitedHandRanks, ref Ranker.FlushHandRanks,
                                ref Ranker.primes, ref Opp7Cards, ref HandOfFiveCards);

                                OppHandCounts[tempRank]++;
                                if (tempRank < highRank) highRank = tempRank; //Replace if a better hand

                            }

                            //So Who Won??
                            //====================================================
                            if (tempPRank <= highRank)
                            {
                                if (tempPRank != highRank)
                                {
                                    if (tempPRank <= tempORank)
                                    {
                                        if (tempPRank == tempORank)
                                        {
                                            //Draw between two known players, but still a win
                                            PlayerResults[3]++;
                                            OppAccompResults[3]++;
                                            OppResults[2]++;
                                        }
                                        else
                                        {
                                            //Player wins over all
                                            PlayerResults[0]++;
                                            OppAccompResults[2]++;
                                            OppResults[2]++;
                                        }
                                    }
                                    else
                                    {
                                        //Accomplice wins over all
                                        PlayerResults[2]++;
                                        OppAccompResults[0]++;
                                        OppResults[2]++;
                                    }
                                }
                                else
                                {
                                    if (tempPRank != tempORank)
                                    {
                                        //Player and Opp Draw, Accomp loses
                                        PlayerResults[1]++;
                                        OppAccompResults[2]++;
                                        OppResults[1]++;

                                    }
                                    else
                                    {
                                        //They all draw
                                        PlayerResults[1]++;
                                        OppAccompResults[1]++;
                                        OppResults[1]++;
                                    }
                                }
                            } //Player has lost now just need to check accomplice
                            else
                            {
                                if (tempORank <= highRank)
                                {
                                    if (tempORank != highRank)
                                    {
                                        //Accomp wins
                                        PlayerResults[2]++;
                                        OppAccompResults[0]++;
                                        OppResults[2]++;
                                    }
                                    else
                                    {
                                        //Draw between accomp and opp
                                        PlayerResults[2]++;
                                        OppAccompResults[1]++;
                                        OppResults[1]++;
                                    }
                                }
                                else
                                {
                                    //Opp losses overall
                                    PlayerResults[2]++;
                                    OppAccompResults[2]++;
                                    OppResults[0]++;

                                }
                            }
                            //====================================================

                            for (int i = 0; i < 7; i++)
                            {
                                boolCardsUsedProbability[Player7Cards[i, 0] - 2, Player7Cards[i, 1]] = false;
                                boolCardsUsedProbability[OppAccomp7Cards[i, 0] - 2, OppAccomp7Cards[i, 1]] = false;
                            }
                            //Remove the scummy opponenets cards
                            for (int j = 0; j < countOppCardsOut; j++) boolCardsUsedProbability[AllOppCards[j, 0] - 2, AllOppCards[j, 1]] = false;

                            break;
                        //=====================================================================================================
                    }

                }
                elasped_TIME = Timer.ElapsedMilliseconds;

            } while (elasped_TIME < LoopTime);
            
        }
        //=======================================================================================================================================


        //=======================================================================================================================================
        //RUN WHEN STATE CHANGES TO SET UP ODDS CALCULATOR
        public void RunOddsSetup()
        {
            //Just in case we ever reached max integer size, reset title bar
            this.Text = "PatsPokerPalLite";

            //Reset the handCount (number of hands played)
            handCount = 0;

            //Reset the Poker Hand Counts etc
            for (int i = 0; i < 7463; i++)
            {
                PlayerHandCounts[i] = 0;
                OppAccompHandCounts[i] = 0;
                OppHandCounts[i] = 0;
            }

            //Reset the Win Counts
            for (int i = 0; i < 4; i++) //Remember [0] stores wins, [1] stores draws and [2] stores draws
            {
                PlayerResults[i] = 0;
                OppAccompResults[i] = 0;
                if(i <3) OppResults[i] = 0;
            }

            //Reset the Hand History rememberer
            countOppCardsOut = 0; //No Cards in history
            for (int i = 0; i < 63; i++)
            {
                AllOppCards[i, 0] = 13; //13 being a no card
                AllOppCards[i, 1] = 4; //4 being a no suit
            }

            //Reset the Different Hands
            for (int i = 0; i < 7; i++)
            {
                Player7Cards[i, 0] = 13; //13 being a no card
                Player7Cards[i, 1] = 4; //4 being a no suit
                OppAccomp7Cards[i, 0] = 13; //13 being a no card
                OppAccomp7Cards[i, 1] = 4; //4 being a no suit
                Opp7Cards[i, 0] = 13; //13 being a no card
                Opp7Cards[i, 1] = 4; //4 being a no suit
            }



            //Harmonize the packs of cards (not sure if needed
            for (int i = 0; i < 13; i++)
            {
                for (int j = 0; j < 4; j++)
                {
                    boolCardsUsedProbability[i,j] = boolCardsUsed[i,j];
                }
            }

            //SET UP THE CARDS WE ALREADY HAVE

            //Now, to ensure we dont spend every f*****g time assigning the cards we have to keep static we do it here in the start up 
            //We assign them all, even if they are not being used just as it is easier, as it is the code in the main 
            //random hand generator loop that will overwrite the correct ones

            for (int i = 0; i < 7; i++)
            {
                //Player hand, consists of cards 2 to 8
                Player7Cards[i, 0] = CardArray[i + 2, 0]+2;
                Player7Cards[i, 1] = CardArray[i + 2, 1];

                //Opp/Accomp Hands is 0,1,4,5,6,7,8
                if (i < 2)
                {
                    OppAccomp7Cards[i, 0] = CardArray[i, 0]+2;
                    OppAccomp7Cards[i, 1] = CardArray[i, 1];
                }
                else
                {
                    OppAccomp7Cards[i, 0] = CardArray[i + 2, 0]+2;
                    OppAccomp7Cards[i, 1] = CardArray[i + 2, 1];
                }

                //Opp Cards are simply 4,5,6,7,8
                if (i > 3)
                {
                    //The minus 4 ensure that we right the Opp Cards from array space 0
                    Opp7Cards[i - 4, 0] = CardArray[i, 0]+2;
                    Opp7Cards[i - 4, 1] = CardArray[i, 1];
                }
            }

            //SET UP COMPLETE
            boolSetUpIsComplete = true;

        }



        //=======================================================================================================================================

        //CALCULATES THE ODDDS OF THE HANDS
        public void CalculateHandOdds()
        {

            //Make all the counters zero

            pSF = 0; //STRAIGHT FLUSH = 1 to 10
            pFK = 0; //FOUR OF A KIND = 11 to 166
            pFH = 0; //FULL HOUSE = 167 to 322
            pFL = 0; //FLUSH = 323 to 1599
            pST = 0; //STRAIGHT = 1600 to 1609
            pTK = 0; //THREE OF A KIND = 1610 to 2467
            pTP = 0; //TWO PAIR = 2468 to 3325
            pOP = 0; //ONE PAIR = 3326 to 6185
            pHC = 0; //HIGH CARD = 6186 to 7462

            aSF = 0; //STRAIGHT FLUSH = 1 to 10
            aFK = 0; //FOUR OF A KIND = 11 to 166
            aFH = 0; //FULL HOUSE = 167 to 322
            aFL = 0; //FLUSH = 323 to 1599
            aST = 0; //STRAIGHT = 1600 to 1609
            aTK = 0; //THREE OF A KIND = 1610 to 2467
            aTP = 0; //TWO PAIR = 2468 to 3325
            aOP = 0; //ONE PAIR = 3326 to 6185
            aHC = 0; //HIGH CARD = 6186 to 7462

            oSF = 0; //STRAIGHT FLUSH = 1 to 10
            oFK = 0; //FOUR OF A KIND = 11 to 166
            oFH = 0; //FULL HOUSE = 167 to 322
            oFL = 0; //FLUSH = 323 to 1599
            oST = 0; //STRAIGHT = 1600 to 1609
            oTK = 0; //THREE OF A KIND = 1610 to 2467
            oTP = 0; //TWO PAIR = 2468 to 3325
            oOP = 0; //ONE PAIR = 3326 to 6185
            oHC = 0; //HIGH CARD = 6186 to 7462

            for (z = 1; z < 11; z++) { pSF += PlayerHandCounts[z]; aSF += OppAccompHandCounts[z]; oSF += OppHandCounts[z]; }
            for (z = 11; z < 167; z++) { pFK += PlayerHandCounts[z]; aFK += OppAccompHandCounts[z]; oFK += OppHandCounts[z]; }
            for (z = 167; z < 323; z++) { pFH += PlayerHandCounts[z]; aFH += OppAccompHandCounts[z]; oFH += OppHandCounts[z]; }
            for (z = 323; z < 1600; z++) { pFL += PlayerHandCounts[z]; aFL += OppAccompHandCounts[z]; oFL += OppHandCounts[z]; }
            for (z = 1600; z < 1610; z++) { pST += PlayerHandCounts[z]; aST += OppAccompHandCounts[z]; oST += OppHandCounts[z]; }
            for (z = 1610; z < 2468; z++) { pTK += PlayerHandCounts[z]; aTK += OppAccompHandCounts[z]; oTK += OppHandCounts[z]; }
            for (z = 2468; z < 3326; z++) { pTP += PlayerHandCounts[z]; aTP += OppAccompHandCounts[z]; oTP += OppHandCounts[z]; }
            for (z = 3326; z < 6186; z++) { pOP += PlayerHandCounts[z]; aOP += OppAccompHandCounts[z]; oOP += OppHandCounts[z]; }
            for (z = 6186; z < 7463; z++) { pHC += PlayerHandCounts[z]; aHC += OppAccompHandCounts[z]; oHC += OppHandCounts[z]; }

            //countOfAllHands = pSF + pFK + pFH + pFL + pST + pTK + pTP + pOP + pHC;

            //System.Diagnostics.Debug.Write("\ncountofallhands = " + countOfAllHands.ToString()+"| handCount = "+handCount.ToString());


            playerOdds_Straight_Flush = (100.0 * pSF) / (handCount);
            playerOdds_Four_Of_A_Kind = (100.0 * pFK) / (handCount);
            playerOdds_Full_HOuse = (100.0 * pFH) / (handCount);
            playerOdds_Flush = (100.0 * pFL) / (handCount);
            playerOdds_Straight = (100.0 * pST) / (handCount);
            playerOdds_Three_Of_A_Kind = (100.0 * pTK) / (handCount);
            playerOdds_Two_Pair = (100.0 * pTP) / (handCount);
            playerOdds_Pair = (100.0 * pOP) / (handCount);
            playerOdds_High_Card = (100.0 * pHC) / (handCount);

            if (chkSecondPlayer)
            {

                //countOfAllHands = aSF + aFK + aFH + aFL + aST + aTK + aTP + aOP + aHC;

                //System.Diagnostics.Debug.Write("| countofallhandsAccompOpp = " + countOfAllHands.ToString());

                oppaccompOdds_Straight_Flush = (100.0 * aSF) / (handCount);
                oppaccompOdds_Four_Of_A_Kind = (100.0 * aFK) / (handCount);
                oppaccompOdds_Full_HOuse = (100.0 * aFH) / (handCount);
                oppaccompOdds_Flush = (100.0 * aFL) / (handCount);
                oppaccompOdds_Straight = (100.0 * aST) / (handCount);
                oppaccompOdds_Three_Of_A_Kind = (100.0 * aTK) / (handCount);
                oppaccompOdds_Two_Pair = (100.0 * aTP) / (handCount);
                oppaccompOdds_Pair = (100.0 * aOP) / (handCount);
                oppaccompOdds_High_Card = (100.0 * aHC) / (handCount);
            }


            if ((numNumberOpponents.Enabled) && (numNumberOpponents.Value > 0))
            {
                //Remember this sum also takes into account the fact that the opps have way more hands (factor of number of them)
                //countOfAllHands = oSF + oFK + oFH + oFL + oST + oTK + oTP + oOP + oHC;
                //System.Diagnostics.Debug.Write("| countofallhandsOpp = " + countOfAllHands.ToString());
                HandCOuntTimesNumOpps = (int)(handCount * numNumberOpponents.Value);

                oppOdds_Straight_Flush = (100.0 * oSF) / (HandCOuntTimesNumOpps);
                oppOdds_Four_Of_A_Kind = (100.0 * oFK) / (HandCOuntTimesNumOpps);
                oppOdds_Full_HOuse = (100.0 * oFH) / (HandCOuntTimesNumOpps);
                oppOdds_Flush = (100.0 * oFL) / (HandCOuntTimesNumOpps);
                oppOdds_Straight = (100.0 * oST) / (HandCOuntTimesNumOpps);
                oppOdds_Three_Of_A_Kind = (100.0 * oTK) / (HandCOuntTimesNumOpps);
                oppOdds_Two_Pair = (100.0 * oTP) / (HandCOuntTimesNumOpps);
                oppOdds_Pair = (100.0 * oOP) / (HandCOuntTimesNumOpps);
                oppOdds_High_Card = (100.0 * oHC) / (HandCOuntTimesNumOpps);
            }

        }
        


        //=======================================================================================================================================


        //Testing the output to ensure that Ace high straight is really the top dog
        private void PrintAllRankCountsToOutput()
        {
            for(int i = 0; i<7263;i++)
            {
                System.Diagnostics.Debug.WriteLine("Rank : " + i.ToString() + " has " + PlayerHandCounts[i] + " Hits");
            }

        }

        private void picIsSecondPlayerCheck_Click(object sender, EventArgs e)
        {
            
            
            //Change the picture for ticks
            if (chkSecondPlayer)
            {
                //then is unchecked so
                chkSecondPlayer = false;
                picIsSecondPlayerCheck.Image = (Image)CheckBoxImages[1];
                //Normal Back of Cards
                picOppCardOne.Image = bmpCardBackGrey;
                picOppCardTwo.Image = bmpCardBackGrey;

            }
            else
            {
                //then is unchecked so
                chkSecondPlayer = true;
                picIsSecondPlayerCheck.Image = (Image)CheckBoxImages[0];
                //Normal Back of Cards
                picOppCardOne.Image = bmpCardBackDark;
                picOppCardTwo.Image = bmpCardBackDark;
            }

            boolSTATEJUSTCHANGED = true;
 

            //Ensure they can be used again (Ensure these cards are act
            if ((CardArray[0, 0] != 13))  
            {
                boolCardsUsed[CardArray[0, 0], CardArray[0, 1]] = false;
                ShiftRank = CardArray[0, 0] + 1;
                if (ShiftRank > 12) ShiftRank = 0;

                g = Graphics.FromImage(bmpCurrentDeck);
                g.DrawImage(bmpCardDeckDark, new Rectangle(ShiftRank * 33, CardArray[0, 1] * 46, 34, 47),
                    ShiftRank * 33, CardArray[0, 1] * 46, 34, 47, GraphicsUnit.Pixel);
                picCardPack.Image = (Image)bmpCurrentDeck;
              
            }
            if ((CardArray[1, 0] != 13))
            {
                boolCardsUsed[CardArray[1, 0], CardArray[1, 1]] = false;
                ShiftRank = CardArray[1, 0] + 1;
                if (ShiftRank > 12) ShiftRank = 0;

                g = Graphics.FromImage(bmpCurrentDeck);
                g.DrawImage(bmpCardDeckDark, new Rectangle(ShiftRank * 33, CardArray[1, 1] * 46, 34, 47),
                    ShiftRank * 33, CardArray[1, 1] * 46, 34, 47, GraphicsUnit.Pixel);
                picCardPack.Image = (Image)bmpCurrentDeck;

            }

            //Reset the cards to none
            CardArray[0, 0] = 13;
            CardArray[0, 1] = 5;
            CardArray[1, 0] = 13;
            CardArray[1, 1] = 5;

            if (chkSecondPlayer)
            {
                //If both the top two are done then set to second row
                if ((CardArray[2, 0] != 13) &&(CardArray[3, 0] != 13))
                    //Set to third card 
                //Set to first card
                numSelectedCard = 0;
            }
            else
            {
                if ((CardArray[2, 0] != 13) && (CardArray[3, 0] != 13))
                    numSelectedCard = 2;
                else
                {
                    if ((CardArray[2, 0] != 13) && (CardArray[3, 0] == 13))
                    numSelectedCard = 3;
                    else numSelectedCard = 2;
                }
                //Otherwise do nothin
            }
            //Now that we have changed the number of players the state has just changed

            boolCardSelected = true; //Ensures border updates
        }

        private void picIsAccompCheck_Click(object sender, EventArgs e)
        {
            if (chkSecondAccomp)
            {
                //then is unchecked so
                chkSecondAccomp = false;
                picIsAccompCheck.Image = (Image)CheckBoxImages[1];

            }
            else
            {
                //then is unchecked so
                chkSecondAccomp = true;
                picIsAccompCheck.Image = (Image)CheckBoxImages[0];
            }
            //Now that we have changed the number type of game to calculate the state has changed
            boolSTATEJUSTCHANGED = true;
        }

        private void pictureBox11_Click(object sender, EventArgs e)
        {  
            if (boolContCalc)
            {
                //then is unchecked so
                boolContCalc = false;
                pictureBox11.Image = (Image)CheckBoxImages[1];

            }
            else
            {
                //then is unchecked so
                boolContCalc = true;
                pictureBox11.Image = (Image)CheckBoxImages[0];
            }

            //We have just changed the state of the check so we tell the program to reset to no calc
            justChangedContCalc = true;
            boolCalcNow = false; //Just so that whenever we change state we start with no calculation
            //lblContCalc.Text = "No"; //Also just to reset my test variable labels!
           
        }

        private void PackFlipShuffle()
        {
            Flipping = true;

            System.Diagnostics.Stopwatch StopWatch = new System.Diagnostics.Stopwatch();
            double checktime = 0;

            g2 = Graphics.FromImage(bmpCurrentDeck);
            //g2.DrawImage(bmpCardDeckDark, 0, 0, bmpCardDeckDark.Width, bmpCardDeckDark.Height);
            //picCardPack.Image = (Image)bmpCurrentDeck;
            StopWatch.Start();

            for (int i = 0; i < 13; i++)
            {
                checktime = StopWatch.ElapsedMilliseconds;
                tempBool = false;
                do
                {
                    if ((StopWatch.ElapsedMilliseconds - checktime) > CardAnimationSpeed) tempBool = true;

                    Application.DoEvents();
                } while (!tempBool);
                for (int j = 0; j < 4; j++)
                {
                    g2.DrawImage(bmpCardBackDark, i * 33, j * 46, 34, 47);
                    picCardPack.Image = (Image)bmpCurrentDeck;


                }
            }

            for (int i = 0; i < 4; i++)
            {
              
                

                for (int j = 0; j < 13; j++)
                {
                    checktime = StopWatch.ElapsedMilliseconds;
                    tempBool = false;
                    do
                    {
                        if ((StopWatch.ElapsedMilliseconds - checktime) > CardAnimationSpeed2) tempBool = true;

                        Application.DoEvents();
                    } while (!tempBool);
                    g2.DrawImage(bmpCardDeckDark, new Rectangle(j * 33, i * 46, 34, 47), j * 33, i * 46, 34, 47, GraphicsUnit.Pixel);
                    picCardPack.Image = (Image)bmpCurrentDeck;


                }

            }
            Flipping = false;
        }

        private void frmPPPlite_Shown(object sender, EventArgs e)
        {
            //Going to use a mouse over event to trigger the start of the program if needs be
            if (!isRunning)
            {
                //Animate
                PackFlipShuffle();
                //Set up check boxes
                MainControlLoop();

            }
        }

        private void CalculateTopHandTypes(ref string Phand, ref double PPerc, ref string P2Hand,
                                                    ref double P2Perc, ref string OpHand, ref double OpPerc)
        {
            //Easily one of the worst coded parts of this program, jsut too tired to make it better

            //PLAYERS MOST LIKELY HAND TYPE

            //Straight Flush
            if ((playerOdds_Straight_Flush > playerOdds_Four_Of_A_Kind) && (playerOdds_Straight_Flush > playerOdds_Full_HOuse) &&
                (playerOdds_Straight_Flush > playerOdds_Flush) && (playerOdds_Straight_Flush > playerOdds_Straight) &&
                (playerOdds_Straight_Flush > playerOdds_Three_Of_A_Kind) && (playerOdds_Straight_Flush > playerOdds_Two_Pair) &&
                (playerOdds_Straight_Flush > playerOdds_Pair) && (playerOdds_Straight_Flush > playerOdds_High_Card))
            {
                Phand = "Straight Flush";
                PPerc = playerOdds_Straight_Flush;
            }
            else
            {


                //Four of a Kind
                if ((playerOdds_Four_Of_A_Kind > playerOdds_Straight_Flush) && (playerOdds_Four_Of_A_Kind > playerOdds_Full_HOuse) &&
                    (playerOdds_Four_Of_A_Kind > playerOdds_Flush) && (playerOdds_Four_Of_A_Kind > playerOdds_Straight) &&
                    (playerOdds_Four_Of_A_Kind > playerOdds_Three_Of_A_Kind) && (playerOdds_Four_Of_A_Kind > playerOdds_Two_Pair) &&
                    (playerOdds_Four_Of_A_Kind > playerOdds_Pair) && (playerOdds_Four_Of_A_Kind > playerOdds_High_Card))
                {
                    Phand = "Four of a Kind";
                    PPerc = playerOdds_Four_Of_A_Kind;
                }
                else
                {

                    //playerOdds_Full_HOuse
                    if ((playerOdds_Full_HOuse > playerOdds_Straight_Flush) && (playerOdds_Full_HOuse > playerOdds_Four_Of_A_Kind) &&
                        (playerOdds_Full_HOuse > playerOdds_Flush) && (playerOdds_Full_HOuse > playerOdds_Straight) &&
                        (playerOdds_Full_HOuse > playerOdds_Three_Of_A_Kind) && (playerOdds_Full_HOuse > playerOdds_Two_Pair) &&
                        (playerOdds_Full_HOuse > playerOdds_Pair) && (playerOdds_Full_HOuse > playerOdds_High_Card))
                    {
                        Phand = "Full House";
                        PPerc = playerOdds_Full_HOuse;
                    }
                    else
                    {

                        // playerOdds_Flush
                        if ((playerOdds_Flush > playerOdds_Straight_Flush) && (playerOdds_Flush > playerOdds_Four_Of_A_Kind) &&
                            (playerOdds_Flush > playerOdds_Full_HOuse) && (playerOdds_Flush > playerOdds_Straight) &&
                            (playerOdds_Flush > playerOdds_Three_Of_A_Kind) && (playerOdds_Flush > playerOdds_Two_Pair) &&
                            (playerOdds_Flush > playerOdds_Pair) && (playerOdds_Flush > playerOdds_High_Card))
                        {
                            Phand = "Flush";
                            PPerc = playerOdds_Flush;
                        }
                        else
                        {


                            // playerOdds_Straight
                            if ((playerOdds_Straight > playerOdds_Straight_Flush) && (playerOdds_Straight > playerOdds_Four_Of_A_Kind) &&
                                (playerOdds_Straight > playerOdds_Full_HOuse) && (playerOdds_Straight > playerOdds_Flush) &&
                                (playerOdds_Straight > playerOdds_Three_Of_A_Kind) && (playerOdds_Straight > playerOdds_Two_Pair) &&
                                (playerOdds_Straight > playerOdds_Pair) && (playerOdds_Straight > playerOdds_High_Card))
                            {
                                Phand = "Straight";
                                PPerc = playerOdds_Straight;
                            }
                            else
                            {

                                // playerOdds_Three_Of_A_Kind
                                if ((playerOdds_Three_Of_A_Kind > playerOdds_Straight_Flush) && (playerOdds_Three_Of_A_Kind > playerOdds_Four_Of_A_Kind) &&
                                    (playerOdds_Three_Of_A_Kind > playerOdds_Full_HOuse) && (playerOdds_Three_Of_A_Kind > playerOdds_Flush) &&
                                    (playerOdds_Three_Of_A_Kind > playerOdds_Straight) && (playerOdds_Three_Of_A_Kind > playerOdds_Two_Pair) &&
                                    (playerOdds_Three_Of_A_Kind > playerOdds_Pair) && (playerOdds_Three_Of_A_Kind > playerOdds_High_Card))
                                {
                                    Phand = "Three of a Kind";
                                    PPerc = playerOdds_Three_Of_A_Kind;
                                }

                                else
                                {

                                    //playerOdds_Two_Pair
                                    if ((playerOdds_Two_Pair > playerOdds_Straight_Flush) && (playerOdds_Two_Pair > playerOdds_Four_Of_A_Kind) &&
                                        (playerOdds_Two_Pair > playerOdds_Full_HOuse) && (playerOdds_Two_Pair > playerOdds_Flush) &&
                                        (playerOdds_Two_Pair > playerOdds_Straight) && (playerOdds_Two_Pair > playerOdds_Three_Of_A_Kind) &&
                                        (playerOdds_Two_Pair > playerOdds_Pair) && (playerOdds_Two_Pair > playerOdds_High_Card))
                                    {
                                        Phand = "Two Pair";
                                        PPerc = playerOdds_Two_Pair;
                                    }
                                    else
                                    {

                                        //playerOdds_Pair
                                        if ((playerOdds_Pair > playerOdds_Straight_Flush) && (playerOdds_Pair > playerOdds_Four_Of_A_Kind) &&
                                            (playerOdds_Pair > playerOdds_Full_HOuse) && (playerOdds_Pair > playerOdds_Flush) &&
                                            (playerOdds_Pair > playerOdds_Straight) && (playerOdds_Pair > playerOdds_Three_Of_A_Kind) &&
                                            (playerOdds_Pair > playerOdds_Two_Pair) && (playerOdds_Pair > playerOdds_High_Card))
                                        {
                                            Phand = "Pair";
                                            PPerc = playerOdds_Pair;
                                        }
                                        else
                                        {
                                            //playerOdds_High_Card
                                            if ((playerOdds_High_Card > playerOdds_Straight_Flush) && (playerOdds_High_Card > playerOdds_Four_Of_A_Kind) &&
                                                (playerOdds_High_Card > playerOdds_Full_HOuse) && (playerOdds_High_Card > playerOdds_Flush) &&
                                                (playerOdds_High_Card > playerOdds_Straight) && (playerOdds_High_Card > playerOdds_Three_Of_A_Kind) &&
                                                (playerOdds_High_Card > playerOdds_Two_Pair) && (playerOdds_High_Card > playerOdds_Pair))
                                            {
                                                Phand = "High Card";
                                                PPerc = playerOdds_High_Card;
                                            }
                                            else
                                            {
                                                Phand = "Top Hands Tied in Percentage";
                                                PPerc = 101;
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            } //End of Else from Straight Flush

            if (chkSecondPlayer)
            {

                //SECOND HANDS MOST LIKELY HAND TYPE

                //Straight Flush
                if ((oppaccompOdds_Straight_Flush > oppaccompOdds_Four_Of_A_Kind) && (oppaccompOdds_Straight_Flush > oppaccompOdds_Full_HOuse) &&
                    (oppaccompOdds_Straight_Flush > oppaccompOdds_Flush) && (oppaccompOdds_Straight_Flush > oppaccompOdds_Straight) &&
                    (oppaccompOdds_Straight_Flush > oppaccompOdds_Three_Of_A_Kind) && (oppaccompOdds_Straight_Flush > oppaccompOdds_Two_Pair) &&
                    (oppaccompOdds_Straight_Flush > oppaccompOdds_Pair) && (oppaccompOdds_Straight_Flush > oppaccompOdds_High_Card))
                {
                    P2Hand = "Straight Flush";
                    P2Perc = oppaccompOdds_Straight_Flush;
                }
                else
                {


                    //Four of a Kind
                    if ((oppaccompOdds_Four_Of_A_Kind > oppaccompOdds_Straight_Flush) && (oppaccompOdds_Four_Of_A_Kind > oppaccompOdds_Full_HOuse) &&
                        (oppaccompOdds_Four_Of_A_Kind > oppaccompOdds_Flush) && (oppaccompOdds_Four_Of_A_Kind > oppaccompOdds_Straight) &&
                        (oppaccompOdds_Four_Of_A_Kind > oppaccompOdds_Three_Of_A_Kind) && (oppaccompOdds_Four_Of_A_Kind > oppaccompOdds_Two_Pair) &&
                        (oppaccompOdds_Four_Of_A_Kind > oppaccompOdds_Pair) && (oppaccompOdds_Four_Of_A_Kind > oppaccompOdds_High_Card))
                    {
                        P2Hand = "Four of a Kind";
                        P2Perc = oppaccompOdds_Four_Of_A_Kind;
                    }
                    else
                    {

                        //oppaccompOdds_Full_HOuse
                        if ((oppaccompOdds_Full_HOuse > oppaccompOdds_Straight_Flush) && (oppaccompOdds_Full_HOuse > oppaccompOdds_Four_Of_A_Kind) &&
                            (oppaccompOdds_Full_HOuse > oppaccompOdds_Flush) && (oppaccompOdds_Full_HOuse > oppaccompOdds_Straight) &&
                            (oppaccompOdds_Full_HOuse > oppaccompOdds_Three_Of_A_Kind) && (oppaccompOdds_Full_HOuse > oppaccompOdds_Two_Pair) &&
                            (oppaccompOdds_Full_HOuse > oppaccompOdds_Pair) && (oppaccompOdds_Full_HOuse > oppaccompOdds_High_Card))
                        {
                            P2Hand = "Full House";
                            P2Perc = oppaccompOdds_Full_HOuse;
                        }
                        else
                        {

                            // oppaccompOdds_Flush
                            if ((oppaccompOdds_Flush > oppaccompOdds_Straight_Flush) && (oppaccompOdds_Flush > oppaccompOdds_Four_Of_A_Kind) &&
                                (oppaccompOdds_Flush > oppaccompOdds_Full_HOuse) && (oppaccompOdds_Flush > oppaccompOdds_Straight) &&
                                (oppaccompOdds_Flush > oppaccompOdds_Three_Of_A_Kind) && (oppaccompOdds_Flush > oppaccompOdds_Two_Pair) &&
                                (oppaccompOdds_Flush > oppaccompOdds_Pair) && (oppaccompOdds_Flush > oppaccompOdds_High_Card))
                            {
                                P2Hand = "Flush";
                                P2Perc = oppaccompOdds_Flush;
                            }
                            else
                            {


                                // oppaccompOdds_Straight
                                if ((oppaccompOdds_Straight > oppaccompOdds_Straight_Flush) && (oppaccompOdds_Straight > oppaccompOdds_Four_Of_A_Kind) &&
                                    (oppaccompOdds_Straight > oppaccompOdds_Full_HOuse) && (oppaccompOdds_Straight > oppaccompOdds_Flush) &&
                                    (oppaccompOdds_Straight > oppaccompOdds_Three_Of_A_Kind) && (oppaccompOdds_Straight > oppaccompOdds_Two_Pair) &&
                                    (oppaccompOdds_Straight > oppaccompOdds_Pair) && (oppaccompOdds_Straight > oppaccompOdds_High_Card))
                                {
                                    P2Hand = "Straight";
                                    P2Perc = oppaccompOdds_Straight;
                                }
                                else
                                {

                                    // oppaccompOdds_Three_Of_A_Kind
                                    if ((oppaccompOdds_Three_Of_A_Kind > oppaccompOdds_Straight_Flush) && (oppaccompOdds_Three_Of_A_Kind > oppaccompOdds_Four_Of_A_Kind) &&
                                        (oppaccompOdds_Three_Of_A_Kind > oppaccompOdds_Full_HOuse) && (oppaccompOdds_Three_Of_A_Kind > oppaccompOdds_Flush) &&
                                        (oppaccompOdds_Three_Of_A_Kind > oppaccompOdds_Straight) && (oppaccompOdds_Three_Of_A_Kind > oppaccompOdds_Two_Pair) &&
                                        (oppaccompOdds_Three_Of_A_Kind > oppaccompOdds_Pair) && (oppaccompOdds_Three_Of_A_Kind > oppaccompOdds_High_Card))
                                    {
                                        P2Hand = "Three of a Kind";
                                        P2Perc = oppaccompOdds_Three_Of_A_Kind;
                                    }

                                    else
                                    {

                                        //oppaccompOdds_Two_Pair
                                        if ((oppaccompOdds_Two_Pair > oppaccompOdds_Straight_Flush) && (oppaccompOdds_Two_Pair > oppaccompOdds_Four_Of_A_Kind) &&
                                            (oppaccompOdds_Two_Pair > oppaccompOdds_Full_HOuse) && (oppaccompOdds_Two_Pair > oppaccompOdds_Flush) &&
                                            (oppaccompOdds_Two_Pair > oppaccompOdds_Straight) && (oppaccompOdds_Two_Pair > oppaccompOdds_Three_Of_A_Kind) &&
                                            (oppaccompOdds_Two_Pair > oppaccompOdds_Pair) && (oppaccompOdds_Two_Pair > oppaccompOdds_High_Card))
                                        {
                                            P2Hand = "Two Pair";
                                            P2Perc = oppaccompOdds_Two_Pair;
                                        }
                                        else
                                        {

                                            //oppaccompOdds_Pair
                                            if ((oppaccompOdds_Pair > oppaccompOdds_Straight_Flush) && (oppaccompOdds_Pair > oppaccompOdds_Four_Of_A_Kind) &&
                                                (oppaccompOdds_Pair > oppaccompOdds_Full_HOuse) && (oppaccompOdds_Pair > oppaccompOdds_Flush) &&
                                                (oppaccompOdds_Pair > oppaccompOdds_Straight) && (oppaccompOdds_Pair > oppaccompOdds_Three_Of_A_Kind) &&
                                                (oppaccompOdds_Pair > oppaccompOdds_Two_Pair) && (oppaccompOdds_Pair > oppaccompOdds_High_Card))
                                            {
                                                P2Hand = "Pair";
                                                P2Perc = oppaccompOdds_Pair;
                                            }
                                            else
                                            {
                                                //oppaccompOdds_High_Card
                                                if ((oppaccompOdds_High_Card > oppaccompOdds_Straight_Flush) && (oppaccompOdds_High_Card > oppaccompOdds_Four_Of_A_Kind) &&
                                                    (oppaccompOdds_High_Card > oppaccompOdds_Full_HOuse) && (oppaccompOdds_High_Card > oppaccompOdds_Flush) &&
                                                    (oppaccompOdds_High_Card > oppaccompOdds_Straight) && (oppaccompOdds_High_Card > oppaccompOdds_Three_Of_A_Kind) &&
                                                    (oppaccompOdds_High_Card > oppaccompOdds_Two_Pair) && (oppaccompOdds_High_Card > oppaccompOdds_Pair))
                                                {
                                                    P2Hand = "High Card";
                                                    P2Perc = oppaccompOdds_High_Card;
                                                }
                                                else
                                                {
                                                    P2Hand = "Top Hands Tied in Percentage";
                                                    P2Perc = 101;
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                } //End of Else from Straight Flush

            }


            if ((numNumberOpponents.Enabled) && (numNumberOpponents.Value > 0))
            {

                //OPPONENTS HANDS MOST LIKELY HAND TYPE

                //Straight Flush
                if ((oppOdds_Straight_Flush > oppOdds_Four_Of_A_Kind) && (oppOdds_Straight_Flush > oppOdds_Full_HOuse) &&
                    (oppOdds_Straight_Flush > oppOdds_Flush) && (oppOdds_Straight_Flush > oppOdds_Straight) &&
                    (oppOdds_Straight_Flush > oppOdds_Three_Of_A_Kind) && (oppOdds_Straight_Flush > oppOdds_Two_Pair) &&
                    (oppOdds_Straight_Flush > oppOdds_Pair) && (oppOdds_Straight_Flush > oppOdds_High_Card))
                {
                    OpHand = "Straight Flush";
                    OpPerc = oppOdds_Straight_Flush;
                }
                else
                {


                    //Four of a Kind
                    if ((oppOdds_Four_Of_A_Kind > oppOdds_Straight_Flush) && (oppOdds_Four_Of_A_Kind > oppOdds_Full_HOuse) &&
                        (oppOdds_Four_Of_A_Kind > oppOdds_Flush) && (oppOdds_Four_Of_A_Kind > oppOdds_Straight) &&
                        (oppOdds_Four_Of_A_Kind > oppOdds_Three_Of_A_Kind) && (oppOdds_Four_Of_A_Kind > oppOdds_Two_Pair) &&
                        (oppOdds_Four_Of_A_Kind > oppOdds_Pair) && (oppOdds_Four_Of_A_Kind > oppOdds_High_Card))
                    {
                        OpHand = "Four of a Kind";
                        OpPerc = oppOdds_Four_Of_A_Kind;
                    }
                    else
                    {

                        //oppOdds_Full_HOuse
                        if ((oppOdds_Full_HOuse > oppOdds_Straight_Flush) && (oppOdds_Full_HOuse > oppOdds_Four_Of_A_Kind) &&
                            (oppOdds_Full_HOuse > oppOdds_Flush) && (oppOdds_Full_HOuse > oppOdds_Straight) &&
                            (oppOdds_Full_HOuse > oppOdds_Three_Of_A_Kind) && (oppOdds_Full_HOuse > oppOdds_Two_Pair) &&
                            (oppOdds_Full_HOuse > oppOdds_Pair) && (oppOdds_Full_HOuse > oppOdds_High_Card))
                        {
                            OpHand = "Full House";
                            OpPerc = oppOdds_Full_HOuse;
                        }
                        else
                        {

                            // oppOdds_Flush
                            if ((oppOdds_Flush > oppOdds_Straight_Flush) && (oppOdds_Flush > oppOdds_Four_Of_A_Kind) &&
                                (oppOdds_Flush > oppOdds_Full_HOuse) && (oppOdds_Flush > oppOdds_Straight) &&
                                (oppOdds_Flush > oppOdds_Three_Of_A_Kind) && (oppOdds_Flush > oppOdds_Two_Pair) &&
                                (oppOdds_Flush > oppOdds_Pair) && (oppOdds_Flush > oppOdds_High_Card))
                            {
                                OpHand = "Flush";
                                OpPerc = oppOdds_Flush;
                            }
                            else
                            {


                                // oppOdds_Straight
                                if ((oppOdds_Straight > oppOdds_Straight_Flush) && (oppOdds_Straight > oppOdds_Four_Of_A_Kind) &&
                                    (oppOdds_Straight > oppOdds_Full_HOuse) && (oppOdds_Straight > oppOdds_Flush) &&
                                    (oppOdds_Straight > oppOdds_Three_Of_A_Kind) && (oppOdds_Straight > oppOdds_Two_Pair) &&
                                    (oppOdds_Straight > oppOdds_Pair) && (oppOdds_Straight > oppOdds_High_Card))
                                {
                                    OpHand = "Straight";
                                    OpPerc = oppOdds_Straight;
                                }
                                else
                                {

                                    // oppOdds_Three_Of_A_Kind
                                    if ((oppOdds_Three_Of_A_Kind > oppOdds_Straight_Flush) && (oppOdds_Three_Of_A_Kind > oppOdds_Four_Of_A_Kind) &&
                                        (oppOdds_Three_Of_A_Kind > oppOdds_Full_HOuse) && (oppOdds_Three_Of_A_Kind > oppOdds_Flush) &&
                                        (oppOdds_Three_Of_A_Kind > oppOdds_Straight) && (oppOdds_Three_Of_A_Kind > oppOdds_Two_Pair) &&
                                        (oppOdds_Three_Of_A_Kind > oppOdds_Pair) && (oppOdds_Three_Of_A_Kind > oppOdds_High_Card))
                                    {
                                        OpHand = "Three of a Kind";
                                        OpPerc = oppOdds_Three_Of_A_Kind;
                                    }

                                    else
                                    {

                                        //oppOdds_Two_Pair
                                        if ((oppOdds_Two_Pair > oppOdds_Straight_Flush) && (oppOdds_Two_Pair > oppOdds_Four_Of_A_Kind) &&
                                            (oppOdds_Two_Pair > oppOdds_Full_HOuse) && (oppOdds_Two_Pair > oppOdds_Flush) &&
                                            (oppOdds_Two_Pair > oppOdds_Straight) && (oppOdds_Two_Pair > oppOdds_Three_Of_A_Kind) &&
                                            (oppOdds_Two_Pair > oppOdds_Pair) && (oppOdds_Two_Pair > oppOdds_High_Card))
                                        {
                                            OpHand = "Two Pair";
                                            OpPerc = oppOdds_Two_Pair;
                                        }
                                        else
                                        {

                                            //oppOdds_Pair
                                            if ((oppOdds_Pair > oppOdds_Straight_Flush) && (oppOdds_Pair > oppOdds_Four_Of_A_Kind) &&
                                                (oppOdds_Pair > oppOdds_Full_HOuse) && (oppOdds_Pair > oppOdds_Flush) &&
                                                (oppOdds_Pair > oppOdds_Straight) && (oppOdds_Pair > oppOdds_Three_Of_A_Kind) &&
                                                (oppOdds_Pair > oppOdds_Two_Pair) && (oppOdds_Pair > oppOdds_High_Card))
                                            {
                                                OpHand = "Pair";
                                                OpPerc = oppOdds_Pair;
                                            }
                                            else
                                            {
                                                //oppOdds_High_Card
                                                if ((oppOdds_High_Card > oppOdds_Straight_Flush) && (oppOdds_High_Card > oppOdds_Four_Of_A_Kind) &&
                                                    (oppOdds_High_Card > oppOdds_Full_HOuse) && (oppOdds_High_Card > oppOdds_Flush) &&
                                                    (oppOdds_High_Card > oppOdds_Straight) && (oppOdds_High_Card > oppOdds_Three_Of_A_Kind) &&
                                                    (oppOdds_High_Card > oppOdds_Two_Pair) && (oppOdds_High_Card > oppOdds_Pair))
                                                {
                                                    OpHand = "High Card";
                                                    OpPerc = oppOdds_High_Card;
                                                }
                                                else
                                                {
                                                    OpHand = "Top Hands Tied in Percentage";
                                                    OpPerc = 101;
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                } //End of Else from Straight Flush

            }
        }


      

    }//END OF FORM CLASS frmPPPLITE

}//END OF NAMESPACE
